"""
Environment loader for SheetImageService.

Mimics the .NET EnvLoader pattern to load .env files from devops folder.
Priority: .env.local (local dev) > .env.docker (Docker) > .env (fallback)
"""

import os
from pathlib import Path
from typing import Optional
from dotenv import load_dotenv


class EnvLoader:
    """
    Loads environment variables from .env files based on environment.
    Follows the same pattern as .NET Shared.Infrastructure.EnvLoader.
    """
    
    @staticmethod
    def load_env_from_solution_root() -> None:
        """
        Load environment variables from .env files in devops folder.
        Priority: .env.local (local dev) > .env.docker (Docker/production) > .env (fallback)
        """
        try:
            environment = EnvLoader._detect_environment()
            env_file_name = EnvLoader._determine_env_file_name(environment)
            
            print(f"Environment: {EnvLoader._get_environment_description(environment)}")
            print(f"Using env file: {env_file_name}")
            
            root_path = EnvLoader._get_solution_root("LeadSheetEcommerce.sln")
            env_path = root_path / "devops" / env_file_name
            
            print(f"Solution Root path: {root_path}")
            print(f"Env file path: {env_path}")
            
            if env_path.exists():
                load_dotenv(env_path, override=True)
                print(f"Successfully loaded: {env_path}")
            else:
                print(f"Env file not found: {env_path}")
                EnvLoader._try_load_fallback_env(root_path)
                
        except FileNotFoundError as e:
            print(f"Env file not found in devops folder: {e}")
            EnvLoader._try_docker_fallback_paths()
    
    @staticmethod
    def _detect_environment() -> str:
        """Detect the current environment type."""
        if EnvLoader._is_docker_environment():
            return "docker"
        elif EnvLoader._is_hybrid_development():
            return "hybrid"
        else:
            return "local"
    
    @staticmethod
    def _is_docker_environment() -> bool:
        """Check if running in Docker container."""
        # Check multiple indicators for Docker/container environment
        return (
            os.getenv("DOTNET_RUNNING_IN_CONTAINER") == "true" or
            os.getenv("ASPNETCORE_ENVIRONMENT") == "Docker" or
            Path("/.dockerenv").exists() or
            (Path("/proc/self/cgroup").exists() and 
             "docker" in Path("/proc/self/cgroup").read_text())
        )
    
    @staticmethod
    def _is_hybrid_development() -> bool:
        """
        Check if running in hybrid development mode.
        (Local app + Docker infrastructure)
        """
        if EnvLoader._is_docker_environment():
            return False  # We're in container, not hybrid
        
        # Check if Docker infrastructure is accessible
        return EnvLoader._is_docker_infrastructure_running()
    
    @staticmethod
    def _is_docker_infrastructure_running() -> bool:
        """Check if Docker infrastructure services are running."""
        try:
            import socket
            sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
            sock.settimeout(1)
            result = sock.connect_ex(("localhost", 5432))  # PostgreSQL port
            sock.close()
            return result == 0
        except Exception:
            return False
    
    @staticmethod
    def _determine_env_file_name(environment: str) -> str:
        """Determine which .env file to load based on environment."""
        if environment == "docker":
            return EnvLoader._get_env_file_if_exists(".env.docker") or ".env"
        elif environment in ("local", "hybrid"):
            return EnvLoader._get_env_file_if_exists(".env.local") or ".env"
        return ".env"
    
    @staticmethod
    def _get_environment_description(environment: str) -> str:
        """Get human-readable environment description."""
        descriptions = {
            "docker": "Docker/Container",
            "local": "Local Development",
            "hybrid": "Hybrid Development (Local App + Docker Infrastructure)"
        }
        return descriptions.get(environment, "Unknown")
    
    @staticmethod
    def _get_env_file_if_exists(file_name: str) -> Optional[str]:
        """Check if .env file exists in devops folder."""
        try:
            root_path = EnvLoader._get_solution_root("LeadSheetEcommerce.sln")
            env_path = root_path / "devops" / file_name
            return file_name if env_path.exists() else None
        except FileNotFoundError:
            return None
    
    @staticmethod
    def _get_solution_root(file_name: str) -> Path:
        """
        Find the solution root by searching for the solution file.
        Mimics .NET GetSolutionRoot behavior.
        """
        current = Path.cwd()
        
        # Search up the directory tree
        while current != current.parent:
            if (current / file_name).exists():
                return current
            current = current.parent
        
        raise FileNotFoundError(f"'{file_name}' file not found up the directory tree.")
    
    @staticmethod
    def _try_load_fallback_env(root_path: Path) -> None:
        """Try to load fallback .env file."""
        fallback_path = root_path / "devops" / ".env"
        if fallback_path.exists():
            print(f"Loading fallback .env: {fallback_path}")
            load_dotenv(fallback_path, override=True)
        else:
            print("No fallback .env file found")
            EnvLoader._try_docker_fallback_paths()
    
    @staticmethod
    def _try_docker_fallback_paths() -> None:
        """Try common Docker paths as fallback."""
        docker_paths = [
            "/devops/.env.docker",
            "/devops/.env",
            "/devops/.env.local",
            "/devops/.env",
            "/src/backend/.env.docker",
            "/src/.env.docker",
            "/app/.env.docker",
            "/src/backend/.env.local",
            "/src/.env.local",
            "/app/.env.local",
            "/src/backend/.env",
            "/src/.env",
            "/app/.env",
            "./devops/.env.docker",
            "./devops/.env.local",
            "./devops/.env",
            "./.env.docker",
            "./.env.local",
            "./.env"
        ]
        
        for path_str in docker_paths:
            path = Path(path_str)
            print(f"Trying fallback path: {path}")
            if path.exists():
                print(f"Found env file at: {path}")
                load_dotenv(path, override=True)
                return
        
        print(f"Current directory: {Path.cwd()}")
        print("Available files in current directory:")
        try:
            for file in Path.cwd().iterdir():
                if file.is_file():
                    print(f"  {file.name}")
        except Exception as ex:
            print(f"Error listing files: {ex}")
        
        print("Could not find any .env file in any location")
        # Don't raise exception - let the application continue without .env


# Load environment variables on module import
EnvLoader.load_env_from_solution_root()
