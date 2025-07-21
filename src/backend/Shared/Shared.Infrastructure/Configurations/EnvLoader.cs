// Ignore Spelling: Env

using DotNetEnv;

namespace Shared.Infrastructure.Configurations
{
    public static class EnvLoader
    {
        /// <summary>
        /// Loads environment variables from .env files based on environment
        /// Priority: .env.local (local dev) > .env.docker (Docker/production) > .env (fallback)
        /// </summary>
        public static void LoadEnvFromSolutionRoot()
        {
            try
            {
                var environment = DetectEnvironment();
                var envFileName = DetermineEnvFileName(environment);
                
                Console.WriteLine($"Environment: {GetEnvironmentDescription(environment)}");
                Console.WriteLine($"Using env file: {envFileName}");
                
                var rootPath = GetSolutionRoot("LeadSheetEcommerce.sln");
                var envPath = Path.Combine(rootPath, "devops", envFileName);

                Console.WriteLine($"Solution Root path: {rootPath}");
                Console.WriteLine($"Env file path: {envPath}");

                if (File.Exists(envPath))
                {
                    Env.Load(envPath);
                    Console.WriteLine($"Successfully loaded: {envPath}");
                }
                else
                {
                    Console.WriteLine($"Env file not found: {envPath}");
                    // Try fallback .env file in devops folder
                    TryLoadFallbackEnv(rootPath);
                }
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Env file not found in devops folder, trying Docker fallback paths...");
                TryDockerFallbackPaths();
            }
        }

        /// <summary>
        /// Legacy method for backward compatibility
        /// </summary>
        public static void LoadEnvFromSolutionRoot(string fileName)
        {
            LoadEnvFromSolutionRoot();
        }

        private static string DetermineEnvFileName(EnvironmentType environment)
        {
            return environment switch
            {
                EnvironmentType.DockerContainer => GetEnvFileIfExists(".env.docker") ?? ".env",
                EnvironmentType.LocalDevelopment => GetEnvFileIfExists(".env.local") ?? ".env",
                EnvironmentType.HybridDevelopment => GetEnvFileIfExists(".env.local") ?? ".env",
                _ => ".env"
            };
        }

        private static EnvironmentType DetectEnvironment()
        {
            // Check if running in Docker container
            if (IsDockerEnvironment())
            {
                return EnvironmentType.DockerContainer;
            }

            // Check if it's hybrid development (local app + Docker infrastructure)
            if (IsHybridDevelopment())
            {
                return EnvironmentType.HybridDevelopment;
            }

            // Default to local development
            return EnvironmentType.LocalDevelopment;
        }

        private static string GetEnvironmentDescription(EnvironmentType environment)
        {
            return environment switch
            {
                EnvironmentType.DockerContainer => "Docker/Container",
                EnvironmentType.LocalDevelopment => "Local Development",
                EnvironmentType.HybridDevelopment => "Hybrid Development (Local App + Docker Infrastructure)",
                _ => "Unknown"
            };
        }

        private static bool IsHybridDevelopment()
        {
            // Check if Docker infrastructure is running but we're not in a container
            // This indicates hybrid development scenario
            if (IsDockerEnvironment()) return false; // We're in container, not hybrid

            // Check if Docker infrastructure services are accessible
            // This is a simple heuristic - in a real scenario you might want more sophisticated detection
            return IsDockerInfrastructureRunning();
        }

        private static bool IsDockerInfrastructureRunning()
        {
            try
            {
                // Check if PostgreSQL is running on Docker port (assuming infrastructure is up)
                using var client = new System.Net.Sockets.TcpClient();
                var task = client.ConnectAsync("localhost", 5432);
                task.Wait(TimeSpan.FromMilliseconds(1000)); // 1 second timeout
                return task.IsCompletedSuccessfully;
            }
            catch
            {
                return false;
            }
        }

        private static string? GetEnvFileIfExists(string fileName)
        {
            try
            {
                var rootPath = GetSolutionRoot("LeadSheetEcommerce.sln");
                var envPath = Path.Combine(rootPath, "devops", fileName);
                return File.Exists(envPath) ? fileName : null;
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }

        private enum EnvironmentType
        {
            LocalDevelopment,
            HybridDevelopment,
            DockerContainer
        }

        private static bool IsDockerEnvironment()
        {
            // Check multiple indicators for Docker/container environment
            return Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                   Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker" ||
                   File.Exists("/.dockerenv") ||
                   (Directory.Exists("/proc/self/cgroup") && 
                    File.Exists("/proc/self/cgroup") &&
                    File.ReadAllText("/proc/self/cgroup").Contains("docker"));
        }

        private static string? GetSolutionRootIfExists(string fileName)
        {
            try
            {
                return GetSolutionRoot(fileName);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }

        private static void TryLoadFallbackEnv(string rootPath)
        {
            var fallbackPath = Path.Combine(rootPath, "devops", ".env");
            if (File.Exists(fallbackPath))
            {
                Console.WriteLine($"Loading fallback .env: {fallbackPath}");
                Env.Load(fallbackPath);
            }
            else
            {
                Console.WriteLine("No fallback .env file found");
                TryDockerFallbackPaths();
            }
        }

        private static void TryDockerFallbackPaths()
        {
            // Try common Docker paths as fallback
            var dockerPaths = new[]
            {
                "/devops/.env.docker",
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
            };

            foreach (var path in dockerPaths)
            {
                Console.WriteLine($"Trying fallback path: {path}");
                if (File.Exists(path))
                {
                    Console.WriteLine($"Found env file at: {path}");
                    Env.Load(path);
                    return;
                }
            }
            
            Console.WriteLine($"Current directory: {Directory.GetCurrentDirectory()}");
            Console.WriteLine("Available files in current directory:");
            try
            {
                foreach (var file in Directory.GetFiles(Directory.GetCurrentDirectory()))
                {
                    Console.WriteLine($"  {file}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error listing files: {ex.Message}");
            }
            
            Console.WriteLine("Could not find any .env file in any location");
            // Don't throw exception - let the application continue without .env
        }

        private static string GetSolutionRoot(string fileName)
        {
            var dir = Directory.GetCurrentDirectory();

            while (dir != null && !File.Exists(Path.Combine(dir, fileName)))
                dir = Directory.GetParent(dir)?.FullName;

            if (dir == null)
                throw new FileNotFoundException($"'{fileName}' file not found up the directory tree.");

            return dir;
        }
    }
}
