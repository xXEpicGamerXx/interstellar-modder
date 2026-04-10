use std::env;
use std::path::Path;

use dotscope::{
    CilAssemblyView,
    metadata::{
        method::MethodBody,
        tables::{AssemblyRefRaw, MemberRefRaw, MethodDefRaw, TableId, TypeDefRaw, TypeRefRaw},
        token::Token,
    },
};

fn main() -> Result<(), String> {
    let path = env::args()
        .nth(1)
        .ok_or_else(|| "usage: cargo run --example inspect_ir -- <path-to-IR.exe>".to_string())?;

    inspect(Path::new(&path))
}

fn inspect(path: &Path) -> Result<(), String> {
    let view = CilAssemblyView::from_path(path).map_err(|e| e.to_string())?;
    let strings = view
        .strings()
        .ok_or_else(|| "Could not read #Strings heap.".to_string())?;
    let tables = view
        .tables()
        .ok_or_else(|| "Could not read metadata tables.".to_string())?;
    let type_defs = tables
        .table::<TypeDefRaw>()
        .ok_or_else(|| "Could not read TypeDef table.".to_string())?;
    let method_defs = tables
        .table::<MethodDefRaw>()
        .ok_or_else(|| "Could not read MethodDef table.".to_string())?;

    let mut init_method = None;

    for type_def in type_defs.iter() {
        let type_name = strings.get(type_def.type_name as usize).map_err(|e| e.to_string())?;
        let type_namespace = strings
            .get(type_def.type_namespace as usize)
            .map_err(|e| e.to_string())?;

        if type_name != "Program" || type_namespace != "Game" {
            continue;
        }

        let method_end = if type_def.rid < type_defs.row_count {
            type_defs
                .get(type_def.rid + 1)
                .ok_or_else(|| format!("Missing TypeDef row {}.", type_def.rid + 1))?
                .method_list
        } else {
            method_defs.row_count + 1
        };

        for method_rid in type_def.method_list..method_end {
            let method = method_defs
                .get(method_rid)
                .ok_or_else(|| format!("Missing MethodDef row {method_rid}."))?;
            let method_name = strings.get(method.name as usize).map_err(|e| e.to_string())?;
            if method_name == "Init" {
                init_method = Some(method.clone());
                break;
            }
        }
    }

    let init_method = init_method.ok_or_else(|| "Could not find Game.Program.Init().".to_string())?;
    println!("MethodDef token: 0x{:08X}", init_method.token.value());
    println!("RVA: 0x{:08X}", init_method.rva);

    let file = view.file();
    let offset = file.rva_to_offset(init_method.rva as usize).map_err(|e| e.to_string())?;
    let body = MethodBody::from(&file.data()[offset..]).map_err(|e| e.to_string())?;
    println!("Header size: {}", body.size_header);
    println!("Code size: {}", body.size_code);
    println!("Exception handlers: {}", body.exception_handlers.len());

    let il = &file.data()[offset + body.size_header..offset + body.size_header + body.size_code];
    let preview_len = il.len().min(16);
    println!("First IL bytes: {}", hex::encode_upper(&il[..preview_len]));

    if il.len() < 5 {
        println!("IL too short to contain injected call.");
        return Ok(());
    }

    let opcode = il[0];
    let token = Token::new(u32::from_le_bytes([il[1], il[2], il[3], il[4]]));
    println!("First opcode: 0x{opcode:02X}");
    println!("First token: 0x{:08X}", token.value());

    if opcode != 0x28 {
        println!("First instruction is not call.");
        return Ok(());
    }

    if token.table() == TableId::MethodDef as u8 {
        let target_method = method_defs
            .get(token.row())
            .ok_or_else(|| format!("Missing MethodDef row {}.", token.row()))?;
        let target_name = strings
            .get(target_method.name as usize)
            .map_err(|e| e.to_string())?;
        println!("Target MethodDef name: {target_name}");

        for type_def in type_defs.iter() {
            let method_end = if type_def.rid < type_defs.row_count {
                type_defs
                    .get(type_def.rid + 1)
                    .ok_or_else(|| format!("Missing TypeDef row {}.", type_def.rid + 1))?
                    .method_list
            } else {
                method_defs.row_count + 1
            };

            if token.row() >= type_def.method_list && token.row() < method_end {
                let owner_name = strings
                    .get(type_def.type_name as usize)
                    .map_err(|e| e.to_string())?;
                let owner_namespace = strings
                    .get(type_def.type_namespace as usize)
                    .map_err(|e| e.to_string())?;
                println!("Owning TypeDef: {owner_namespace}.{owner_name}");
                break;
            }
        }

        return Ok(());
    }

    let member_refs = tables
        .table::<MemberRefRaw>()
        .ok_or_else(|| "Could not read MemberRef table.".to_string())?;
    let member_ref = member_refs
        .get(token.row())
        .ok_or_else(|| format!("Missing MemberRef row {}.", token.row()))?;
    let member_name = strings
        .get(member_ref.name as usize)
        .map_err(|e| e.to_string())?;
    println!("MemberRef name: {member_name}");

    if member_ref.class.token.table() != TableId::TypeRef as u8 {
        println!("MemberRef parent is not TypeRef.");
        return Ok(());
    }

    let type_refs = tables
        .table::<TypeRefRaw>()
        .ok_or_else(|| "Could not read TypeRef table.".to_string())?;
    let type_ref = type_refs
        .get(member_ref.class.row)
        .ok_or_else(|| format!("Missing TypeRef row {}.", member_ref.class.row))?;
    let type_name = strings
        .get(type_ref.type_name as usize)
        .map_err(|e| e.to_string())?;
    let type_namespace = strings
        .get(type_ref.type_namespace as usize)
        .map_err(|e| e.to_string())?;
    println!("TypeRef: {type_namespace}.{type_name}");

    if type_ref.resolution_scope.token.table() != TableId::AssemblyRef as u8 {
        println!("TypeRef scope is not AssemblyRef.");
        return Ok(());
    }

    let assembly_refs = tables
        .table::<AssemblyRefRaw>()
        .ok_or_else(|| "Could not read AssemblyRef table.".to_string())?;
    let assembly_ref = assembly_refs
        .get(type_ref.resolution_scope.row)
        .ok_or_else(|| format!("Missing AssemblyRef row {}.", type_ref.resolution_scope.row))?;
    let assembly_name = strings
        .get(assembly_ref.name as usize)
        .map_err(|e| e.to_string())?;
    println!("AssemblyRef: {assembly_name}");

    Ok(())
}
