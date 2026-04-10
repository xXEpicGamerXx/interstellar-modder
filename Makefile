DIST_DIR := dist
LOADER_VERSION := $(shell sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/IRModLoader/IRModLoader.csproj | head -n 1)
PACKAGE_NAME := interstellar-modder-$(LOADER_VERSION)
PACKAGE_DIR := $(DIST_DIR)/$(PACKAGE_NAME)
PAYLOAD_DIR := $(PACKAGE_DIR)/Build/interstellar-modder
LINUX_TARGET := x86_64-unknown-linux-musl
WINDOWS_TARGET := x86_64-pc-windows-gnu
LINUX_INSTALLER = target/$(LINUX_TARGET)/release/interstellar-modder
WINDOWS_INSTALLER = target/$(WINDOWS_TARGET)/release/interstellar-modder.exe

.PHONY: release clean-dist build-loader build-linux-installer build-windows-installer

release: clean-dist build-loader build-linux-installer build-windows-installer
	mkdir -p "$(PAYLOAD_DIR)"
	cp src/IRModLoader/bin/Debug/net472/* "$(PAYLOAD_DIR)/"
	cp src/IRModBootstrap/bin/Debug/net472/* "$(PAYLOAD_DIR)/"
	dotnet run --project src/IRModTool/IRModTool.csproj -- write-loader-manifest
	cp "$(LINUX_INSTALLER)" "$(PACKAGE_DIR)/interstellar-modder"
	cp "$(WINDOWS_INSTALLER)" "$(PACKAGE_DIR)/interstellar-modder.exe"
	cd "$(DIST_DIR)" && zip -qr "$(PACKAGE_NAME).zip" "$(PACKAGE_NAME)"
	rm -rf "$(PACKAGE_DIR)"

clean-dist:
	mkdir -p "$(DIST_DIR)"
	rm -rf "$(DIST_DIR)"/*

build-loader:
	dotnet build src/IRModLoader/IRModLoader.csproj
	dotnet build src/IRModBootstrap/IRModBootstrap.csproj

build-linux-installer:
	cargo build --release -p interstellar-modder --target "$(LINUX_TARGET)"

build-windows-installer:
	cargo build --release -p interstellar-modder --target "$(WINDOWS_TARGET)"
