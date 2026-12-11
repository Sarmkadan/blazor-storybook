using Microsoft.Extensions.Options;

namespace BlazorStorybook;

/// <summary>
/// Validates <see cref="StorybookOptions"/> instances, usable both through
/// <see cref="IValidateOptions{TOptions}"/> (DI) and the static
/// <see cref="GetErrors"/> helper (without DI).
/// </summary>
public sealed class StorybookOptionsValidator : IValidateOptions<StorybookOptions>
{
    /// <summary>
    /// Validates the given <see cref="StorybookOptions"/> instance.
    /// </summary>
    /// <param name="name">The options name (ignored).</param>
    /// <param name="options">The options instance to validate.</param>
    /// <returns>
    /// <see cref="ValidateOptionsResult.Success"/> when all rules pass;
    /// otherwise a failure containing one message per violated rule.
    /// </returns>
    public ValidateOptionsResult Validate(string? name, StorybookOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = GetErrors(options);

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }

    /// <summary>
    /// Returns all validation errors for the given <paramref name="options"/> without
    /// requiring dependency injection.
    /// </summary>
    /// <param name="options">The options to validate.</param>
    /// <returns>An empty list when the options are valid; otherwise one message per violated rule.</returns>
    public static IReadOnlyList<string> GetErrors(StorybookOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        // BasePath: non-empty, starts with '/', no whitespace.
        if (string.IsNullOrEmpty(options.BasePath))
        {
            errors.Add("BasePath must not be empty.");
        }
        else
        {
            if (!options.BasePath.StartsWith('/'))
            {
                errors.Add("BasePath must start with '/'.");
            }

            if (options.BasePath.Any(char.IsWhiteSpace))
            {
                errors.Add("BasePath must not contain whitespace.");
            }

            // Story URLs are split on '?' and '#', so a BasePath containing them can never match.
            if (options.BasePath.IndexOfAny(['?', '#']) >= 0)
            {
                errors.Add("BasePath must not contain '?' or '#'.");
            }
        }

        // Title: non-empty.
        if (string.IsNullOrWhiteSpace(options.Title))
        {
            errors.Add("Title must not be empty.");
        }

        // DiffThreshold: [0, 1] (NaN fails every comparison, so it is rejected explicitly).
        if (double.IsNaN(options.DiffThreshold) || options.DiffThreshold < 0 || options.DiffThreshold > 1)
        {
            errors.Add("DiffThreshold must be between 0 and 1 (inclusive).");
        }

        // BaselineDirectory: non-empty.
        if (string.IsNullOrEmpty(options.BaselineDirectory))
        {
            errors.Add("BaselineDirectory must not be empty.");
        }

        // DiffOutputDirectory: non-empty.
        if (string.IsNullOrEmpty(options.DiffOutputDirectory))
        {
            errors.Add("DiffOutputDirectory must not be empty.");
        }

        // BaselineDirectory and DiffOutputDirectory must differ and must not nest the baseline inside the diff output.
        if (!string.IsNullOrEmpty(options.BaselineDirectory)
            && !string.IsNullOrEmpty(options.DiffOutputDirectory))
        {
            var baseline = TryGetNormalizedDirectory(options.BaselineDirectory, "BaselineDirectory", errors);
            var diff = TryGetNormalizedDirectory(options.DiffOutputDirectory, "DiffOutputDirectory", errors);

            if (baseline is not null && diff is not null)
            {
                var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

                if (string.Equals(baseline, diff, comparison))
                {
                    errors.Add("BaselineDirectory and DiffOutputDirectory must not be equal.");
                }
                else
                {
                    var diffPrefix = Path.EndsInDirectorySeparator(diff) ? diff : diff + Path.DirectorySeparatorChar;

                    if (baseline.StartsWith(diffPrefix, comparison))
                    {
                        errors.Add("BaselineDirectory must not be inside DiffOutputDirectory.");
                    }
                }
            }
        }

        // Viewports: non-empty, all Width/Height > 0, DeviceScaleFactor > 0.
        if (options.Viewports is null || options.Viewports.Count == 0)
        {
            errors.Add("Viewports must contain at least one entry.");
        }
        else
        {
            for (var i = 0; i < options.Viewports.Count; i++)
            {
                var vp = options.Viewports[i];

                if (vp.Width <= 0)
                {
                    errors.Add($"Viewports[{i}].Width must be greater than 0.");
                }

                if (vp.Height <= 0)
                {
                    errors.Add($"Viewports[{i}].Height must be greater than 0.");
                }

                if (vp.DeviceScaleFactor <= 0)
                {
                    errors.Add($"Viewports[{i}].DeviceScaleFactor must be greater than 0.");
                }
            }
        }

        return errors;
    }

    private static string? TryGetNormalizedDirectory(string path, string name, List<string> errors)
    {
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            errors.Add($"{name} is not a valid path.");
            return null;
        }
    }
}
