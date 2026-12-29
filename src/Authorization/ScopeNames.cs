namespace Rocket.Surgery.LaunchPad.Authorization;

internal static class ScopeNames
{
    // White space separates the scopes of a claim, so a scope that has any could never be found in one.
    public static void Require(string? scope, string parameter)
    {
        if (string.IsNullOrEmpty(scope) || scope.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException($"\"{scope}\" can't be a scope: it is blank or has white space in it. Name each scope on its own.", parameter);
        }
    }
}
