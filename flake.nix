{
  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixpkgs-unstable";
    flake-utils.url = "github:numtide/flake-utils";
    vs-linux = {
      url = "https://cdn.vintagestory.at/gamefiles/stable/vs_server_linux-x64_1.22.7.tar.gz";
      flake = false;
    };
    vs-osx = {
      url = "https://cdn.vintagestory.at/gamefiles/stable/vs_client_osx-arm64_1.22.7.tar.gz";
      flake = false;
    };
  };

  outputs = { nixpkgs, flake-utils, vs-osx, vs-linux, ... }:
    flake-utils.lib.eachDefaultSystem (system:
      let
        pkgs = import nixpkgs {
          inherit system;
        };
        dotnet = pkgs.dotnetCorePackages.sdk_10_0;
        isMac = pkgs.stdenv.hostPlatform.isDarwin;
        vs-server = if isMac then "${vs-osx}" else "${vs-linux}";
      in {
        devShells.default = pkgs.mkShell {
          packages = [ dotnet pkgs.nodejs_24 ];
          DOTNET_CLI_TELEMETRY_OPTOUT = "1";
          ASTRO_TELEMETRY_DISABLED = "1";
          VINTAGE_STORY = "${vs-server}";
          
          shellHook = ''
            ln -sfn ${vs-server} .vintagestory
            ln -sfn ${dotnet}/share/dotnet .dotnet
          '';
        };
      });
}