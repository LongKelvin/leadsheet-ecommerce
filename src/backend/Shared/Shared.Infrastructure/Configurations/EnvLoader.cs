// Ignore Spelling: Env

using DotNetEnv;

namespace Shared.Infrastructure.Configurations
{
    public static class EnvLoader
    {
        public static void LoadEnvFromSolutionRoot(string fileName = ".env")
        {
            var rootPath = GetSolutionRoot(fileName);
            var envPath = Path.Combine(rootPath, fileName);

            if (File.Exists(envPath))
                Env.Load(envPath);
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
