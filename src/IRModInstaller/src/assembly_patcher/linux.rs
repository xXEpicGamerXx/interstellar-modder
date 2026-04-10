use std::fs;
use std::path::Path;

use dotscope::{
    metadata::{
        signatures::{SignatureMethod, SignatureParameter, SignatureSzArray, TypeSignature, encode_method_signature},
        tables::{AssemblyRefBuilder, CodedIndex, CodedIndexType, MemberRefBuilder, TableId, TypeDefBuilder, TypeDefRaw},
        token::Token,
    },
    CilAssembly, CilAssemblyView, MethodBuilder,
};

use crate::assembly_patcher::ToolResult;
use crate::install_paths;

const BOOTSTRAP_NAMESPACE: &str = "IRModLoader";
const WRAPPER_TYPE_NAME: &str = "InstallerEntrypointBootstrap";
const WRAPPER_METHOD_NAME: &str = "Main";

pub fn install(build_root: &Path, _loader_version: &str) -> ToolResult<()> {
    let game_path = install_paths::game_executable(build_root);
    let backup_path = install_paths::backup_executable(build_root);
    let temp_path = game_path.with_extension("exe.tmp");

    ensure_file(&game_path, "Game executable")?;
    ensure_file(&install_paths::loader_assembly(build_root), "Loader assembly")?;

    if is_patched(build_root)? {
        return Ok(());
    }

    if !backup_path.is_file() {
        fs::copy(&game_path, &backup_path).map_err(display_error)?;
    }

    let original_entry_token = {
        let view = CilAssemblyView::from_path(&game_path).map_err(display_error)?;
        view.cor20header().entry_point_token
    };

    {
        let view = CilAssemblyView::from_path(&game_path).map_err(display_error)?;
        let mut mutable_assembly = CilAssembly::new(view);
        add_entrypoint_wrapper(&mut mutable_assembly, original_entry_token)?;
        mutable_assembly.to_file(&temp_path).map_err(display_error)?;
    }

    let wrapper_token = find_wrapper_token(&temp_path)?;
    patch_entry_point_token(&temp_path, wrapper_token.value())?;

    fs::copy(&temp_path, &game_path).map_err(display_error)?;
    fs::remove_file(temp_path).map_err(display_error)?;
    Ok(())
}

pub fn is_patched(build_root: &Path) -> ToolResult<bool> {
    let game_path = install_paths::game_executable(build_root);
    let view = CilAssemblyView::from_path(&game_path).map_err(display_error)?;
    let token = Token::new(view.cor20header().entry_point_token);
    is_wrapper_token(&view, token)
}

pub fn uninstall(build_root: &Path) -> ToolResult<()> {
    let game_path = install_paths::game_executable(build_root);
    let backup_path = install_paths::backup_executable(build_root);

    if backup_path.is_file() {
        println!("Restoring backup...");
        fs::copy(&backup_path, &game_path).map_err(display_error)?;
        fs::remove_file(&backup_path).map_err(display_error)?;
    }

    Ok(())
}

pub fn rollback_failed_install(build_root: &Path) {
    let game_path = install_paths::game_executable(build_root);
    let backup_path = install_paths::backup_executable(build_root);

    if backup_path.is_file() {
        let _ = fs::copy(&backup_path, &game_path);
        let _ = fs::remove_file(&backup_path);
    }
}

pub fn has_restore_backup(build_root: &Path) -> bool {
    install_paths::backup_executable(build_root).is_file()
}

fn add_entrypoint_wrapper(
    assembly: &mut CilAssembly,
    original_entry_token: u32,
) -> ToolResult<Token> {
    let core_library = assembly
        .find_core_library_ref()
        .ok_or_else(|| "Could not find the core library assembly reference.".to_string())?;
    let next_field_rid = assembly.next_rid(TableId::Field).map_err(display_error)?;
    let next_method_rid = assembly.next_rid(TableId::MethodDef).map_err(display_error)?;
    let object_type = add_core_type_ref(assembly, &core_library, "System", "Object")?;

    let helper_signature = method_signature(
        false,
        TypeSignature::Void,
        vec![
            TypeSignature::I4,
            TypeSignature::SzArray(SignatureSzArray {
                modifiers: Vec::new(),
                base: Box::new(TypeSignature::String),
            }),
        ],
    )?;
    let helper_type = add_loader_type_ref(assembly, "LoaderEntryPoint")?;
    let helper_ref = add_member_ref(
        assembly,
        "InitializeAndInvokeOriginal",
        CodedIndex::new(
            TableId::TypeRef,
            helper_type.row(),
            CodedIndexType::MemberRefParent,
        ),
        helper_signature,
    )?;

    TypeDefBuilder::new()
        .name(WRAPPER_TYPE_NAME)
        .namespace(BOOTSTRAP_NAMESPACE)
        .flags(0x0010_0000)
        .extends(CodedIndex::new(
            TableId::TypeRef,
            object_type.row(),
            CodedIndexType::TypeDefOrRef,
        ))
        .field_list(next_field_rid)
        .method_list(next_method_rid)
        .build(assembly)
        .map_err(display_error)?;

    let wrapper_method = MethodBuilder::new(WRAPPER_METHOD_NAME)
        .private()
        .static_method()
        .parameter(
            "args",
            TypeSignature::SzArray(SignatureSzArray {
                modifiers: Vec::new(),
                base: Box::new(TypeSignature::String),
            }),
        )
        .returns(TypeSignature::Void)
        .implementation(move |body| {
            body.implementation(move |asm| {
                asm.ldc_i4(original_entry_token as i32)?
                    .ldarg_0()?
                    .call(helper_ref)?
                    .ret()?;
                Ok(())
            })
        })
        .build(assembly)
        .map_err(display_error)?;

    wrapper_method.placeholder_token().ok_or_else(|| {
        "Failed to create a placeholder token for the Linux entrypoint wrapper.".to_string()
    })
}

fn find_wrapper_token(path: &Path) -> ToolResult<Token> {
    let view = CilAssemblyView::from_path(path).map_err(display_error)?;
    let strings = view
        .strings()
        .ok_or_else(|| "Could not read the #Strings heap.".to_string())?;
    let tables = view
        .tables()
        .ok_or_else(|| "Could not read metadata tables.".to_string())?;
    let type_defs = tables
        .table::<TypeDefRaw>()
        .ok_or_else(|| "Could not read the TypeDef table.".to_string())?;

    for type_def in type_defs.iter() {
        let type_name = strings
            .get(type_def.type_name as usize)
            .map_err(display_error)?;
        let type_namespace = strings
            .get(type_def.type_namespace as usize)
            .map_err(display_error)?;

        if type_name == WRAPPER_TYPE_NAME && type_namespace == BOOTSTRAP_NAMESPACE {
            return Ok(Token::new((TableId::MethodDef as u32) << 24 | type_def.method_list));
        }
    }

    Err("Could not resolve the Linux entrypoint wrapper after patching.".to_string())
}

fn is_wrapper_token(view: &CilAssemblyView, token: Token) -> ToolResult<bool> {
    if token.table() != TableId::MethodDef as u8 {
        return Ok(false);
    }

    let strings = view
        .strings()
        .ok_or_else(|| "Could not read the #Strings heap.".to_string())?;
    let tables = view
        .tables()
        .ok_or_else(|| "Could not read metadata tables.".to_string())?;
    let method_defs = tables
        .table::<dotscope::metadata::tables::MethodDefRaw>()
        .ok_or_else(|| "Could not read the MethodDef table.".to_string())?;
    let type_defs = tables
        .table::<TypeDefRaw>()
        .ok_or_else(|| "Could not read the TypeDef table.".to_string())?;
    let method = method_defs
        .get(token.row())
        .ok_or_else(|| format!("Could not resolve MethodDef token 0x{:08X}.", token.value()))?;

    if strings.get(method.name as usize).map_err(display_error)? != WRAPPER_METHOD_NAME {
        return Ok(false);
    }

    let owner = type_defs
        .iter()
        .find(|type_def| {
            let method_end = if type_def.rid < type_defs.row_count {
                type_defs
                    .get(type_def.rid + 1)
                    .map(|next| next.method_list)
                    .unwrap_or(method_defs.row_count + 1)
            } else {
                method_defs.row_count + 1
            };

            token.row() >= type_def.method_list && token.row() < method_end
        })
        .ok_or_else(|| format!("Could not resolve owning type for MethodDef row {}.", token.row()))?;

    Ok(strings
        .get(owner.type_name as usize)
        .map_err(display_error)?
        == WRAPPER_TYPE_NAME
        && strings
            .get(owner.type_namespace as usize)
            .map_err(display_error)?
            == BOOTSTRAP_NAMESPACE)
}

fn patch_entry_point_token(path: &Path, token: u32) -> ToolResult<()> {
    let bytes = fs::read(path).map_err(display_error)?;
    let file = dotscope::File::from_mem(bytes.clone()).map_err(display_error)?;
    let (clr_rva, clr_size) = file
        .clr()
        .ok_or_else(|| "Could not locate the CLR header in IR.exe.".to_string())?;
    if clr_size < 24 {
        return Err("The CLR header in IR.exe is too small.".to_string());
    }

    let cor20_offset = file
        .rva_to_offset(clr_rva)
        .map_err(display_error)?;
    let entry_point_offset = cor20_offset + 20;

    let mut patched = bytes;
    patched
        .get_mut(entry_point_offset..entry_point_offset + 4)
        .ok_or_else(|| "Could not locate the CLR entry point token in the file.".to_string())?
        .copy_from_slice(&token.to_le_bytes());

    fs::write(path, patched).map_err(display_error)
}

fn add_core_type_ref(
    assembly: &mut CilAssembly,
    core_library: &CodedIndex,
    namespace: &str,
    name: &str,
) -> ToolResult<Token> {
    let type_ref = dotscope::metadata::tables::TypeRefBuilder::new()
        .name(name)
        .namespace(namespace)
        .resolution_scope(CodedIndex::new(
            TableId::AssemblyRef,
            core_library.row,
            CodedIndexType::ResolutionScope,
        ))
        .build(assembly)
        .map_err(display_error)?;

    type_ref.placeholder_token().ok_or_else(|| {
        format!("Failed to create a placeholder token for {namespace}.{name}.")
    })
}

fn add_loader_type_ref(assembly: &mut CilAssembly, name: &str) -> ToolResult<Token> {
    let loader_assembly = if let Some(existing) = assembly.find_assembly_ref_by_name("IRModLoader") {
        existing
    } else {
        let assembly_ref = AssemblyRefBuilder::new()
            .name("IRModLoader")
            .build(assembly)
            .map_err(display_error)?;
        CodedIndex::new(
            TableId::AssemblyRef,
            assembly_ref.placeholder(),
            CodedIndexType::Implementation,
        )
    };

    let type_ref = dotscope::metadata::tables::TypeRefBuilder::new()
        .name(name)
        .namespace(BOOTSTRAP_NAMESPACE)
        .resolution_scope(CodedIndex::new(
            TableId::AssemblyRef,
            loader_assembly.row,
            CodedIndexType::ResolutionScope,
        ))
        .build(assembly)
        .map_err(display_error)?;

    type_ref
        .placeholder_token()
        .ok_or_else(|| format!("Failed to create a placeholder token for {BOOTSTRAP_NAMESPACE}.{name}."))
}

fn add_member_ref(
    assembly: &mut CilAssembly,
    name: &str,
    parent: CodedIndex,
    signature: Vec<u8>,
) -> ToolResult<Token> {
    let member_ref = MemberRefBuilder::new()
        .name(name)
        .class(parent)
        .signature(&signature)
        .build(assembly)
        .map_err(display_error)?;

    member_ref
        .placeholder_token()
        .ok_or_else(|| format!("Failed to create a placeholder token for member reference {name}."))
}

fn method_signature(
    has_this: bool,
    return_type: TypeSignature,
    parameters: Vec<TypeSignature>,
) -> ToolResult<Vec<u8>> {
    encode_method_signature(&SignatureMethod {
        has_this,
        explicit_this: false,
        default: true,
        vararg: false,
        cdecl: false,
        stdcall: false,
        thiscall: false,
        fastcall: false,
        param_count_generic: 0,
        param_count: parameters.len() as u32,
        return_type: SignatureParameter {
            modifiers: Vec::new(),
            by_ref: false,
            base: return_type,
        },
        params: parameters
            .into_iter()
            .map(|parameter_type| SignatureParameter {
                modifiers: Vec::new(),
                by_ref: false,
                base: parameter_type,
            })
            .collect(),
        varargs: Vec::new(),
    })
    .map_err(display_error)
}

fn ensure_file(path: &Path, label: &str) -> ToolResult<()> {
    if path.is_file() {
        Ok(())
    } else {
        Err(format!("{label} does not exist: {}", path.display()))
    }
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
