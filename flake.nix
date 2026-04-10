{
  description = "Interstellar Rift modding workspace";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";
    fenix = {
      url = "github:nix-community/fenix";
      inputs.nixpkgs.follows = "nixpkgs";
    };
    flake-utils.url = "github:numtide/flake-utils";
  };

  outputs = { self, nixpkgs, fenix, flake-utils }:
    flake-utils.lib.eachDefaultSystem (system:
      let
        pkgs = import nixpkgs { inherit system; };
        rustToolchain = with fenix.packages.${system}; combine [
          stable.cargo
          stable.rustc
          stable.clippy
          stable.rustfmt
          stable.rust-src
          targets.x86_64-unknown-linux-musl.stable.rust-std
          targets.x86_64-pc-windows-gnu.stable.rust-std
        ];
        muslCompiler = pkgs.pkgsStatic.stdenv.cc;
        windowsCompiler = pkgs.pkgsCross.mingwW64.stdenv.cc;
        windowsBinutils = pkgs.pkgsCross.mingwW64.stdenv.cc.bintools;
        windowsPthreads = pkgs.pkgsCross.mingwW64.windows.pthreads;
      in
      {
        devShells.default = pkgs.mkShell {
          packages = with pkgs; [
            dotnet-sdk_8
            mono
            nuget
            rustToolchain
            rust-analyzer
            file
            binutils
            gnumake
            zip
            windowsCompiler
            windowsBinutils
          ];

          DOTNET_CLI_TELEMETRY_OPTOUT = "1";
          DOTNET_NOLOGO = "1";
          RUST_SRC_PATH = "${rustToolchain}/lib/rustlib/src/rust/library";
          CARGO_TARGET_X86_64_UNKNOWN_LINUX_MUSL_LINKER =
            "${muslCompiler}/bin/${muslCompiler.targetPrefix}cc";
          CARGO_TARGET_X86_64_PC_WINDOWS_GNU_AR =
            "${windowsBinutils}/bin/${windowsCompiler.targetPrefix}ar";
          CARGO_TARGET_X86_64_PC_WINDOWS_GNU_LINKER =
            "${windowsCompiler}/bin/${windowsCompiler.targetPrefix}cc";
          CARGO_TARGET_X86_64_PC_WINDOWS_GNU_RUSTFLAGS =
            "-L native=${windowsPthreads}/lib";
        };
      });
}
