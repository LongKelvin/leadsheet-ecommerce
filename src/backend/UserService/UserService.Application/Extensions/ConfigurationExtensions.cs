using Microsoft.Extensions.Configuration;

namespace UserService.Application.Extensions
{
    /// <summary>
    /// This class contains extension methods for the IConfiguration interface to facilitate
    /// </summary>
    public static class ConfigurationExtensions
    {
        /// <summary>
        /// This method retrieves the Google authentication configuration section from the provided configuration.
        /// </summary>
        /// <param name="configuration"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static IConfigurationSection GetGoogleAuthSection(this IConfiguration configuration)
        {
            var section = configuration.GetSection("Authentication:Google");
            if (!section.Exists())
            {
                throw new InvalidOperationException("Google authentication configuration section is missing.");
            }
            return section;
        }

        /// <summary>
        /// This method retrieves the value from the configuration based on the provided key.
        /// </summary>
        /// <param name="configuration"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static string GetRequiredValue(this IConfiguration configuration, string key)
        {
            var value = configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Configuration value for '{key}' is missing.");
            }
            return value;
        }

        /// <summary>
        /// This method retrieves the environment variable value based on the provided key.
        /// </summary>
        /// <param name="configuration"></param>
        /// <param name="envKey"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public static string GetRequiredEnv(this IConfiguration configuration, string envKey)
        {
            var value = Environment.GetEnvironmentVariable(envKey);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Environment variable '{envKey}' is not set.");
            }
            return value;
        }

        /// <summary>
        /// This method retrieves the environment variable value based on the configuration key.
        /// </summary>
        /// <param name="configuration"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <summary>
        public static string GetMappedEnvSecret(this IConfiguration configuration, string configKey)
        {
            var envKey = configuration[configKey];
            if (string.IsNullOrWhiteSpace(envKey))
            {
                throw new InvalidOperationException($"Configuration key '{configKey}' is not set.");
            }

            var value = Environment.GetEnvironmentVariable(envKey);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Environment variable '{envKey}' is not set.");
            }

            return value;
        }

        // Method to get the env from configuration section and then retrieve the environment variable
        public static string GetMappedEnvSecret(this IConfiguration configuration, string sectionKey, string configKey)
        {
            var section = configuration.GetSection(sectionKey);
            if (!section.Exists())
            {
                throw new InvalidOperationException($"Configuration section '{sectionKey}' is missing.");
            }
            var envKey = section[configKey];
            if (string.IsNullOrWhiteSpace(envKey))
            {
                throw new InvalidOperationException($"Configuration key '{configKey}' in section '{sectionKey}' is not set.");
            }
            return GetRequiredEnv(configuration, envKey);
        }
    }
}