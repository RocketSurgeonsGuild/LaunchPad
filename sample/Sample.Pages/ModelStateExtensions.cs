using Microsoft.AspNetCore.Mvc.ModelBinding;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Operations;

namespace Sample.Pages;

/// <summary>Shows on a form why its request wasn't done.</summary>
internal static class ModelStateExtensions
{
    /// <summary>Adds each failure of a rejected request to the field it is about, and the message of any other problem to the form.</summary>
    /// <param name="modelState">The page's model state.</param>
    /// <param name="problem">The problem.</param>
    /// <param name="model">The name of the property the form binds to, which the names of its fields start with.</param>
    public static void AddProblem(this ModelStateDictionary modelState, IProblemDetailsData problem, string model)
    {
        if (problem is not UnprocessableEntity { Errors.Count: > 0 } rejected)
        {
            modelState.AddModelError(string.Empty, problem.Message());
            return;
        }

        foreach (var (property, errors) in rejected.Errors)
        {
            foreach (var error in errors) modelState.AddModelError(property.Length == 0 ? "" : $"{model}.{property}", error.Message);
        }
    }
}
