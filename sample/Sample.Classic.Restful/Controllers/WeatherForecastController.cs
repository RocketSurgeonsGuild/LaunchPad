using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sample.Classic.Restful.Controllers;

// Sends no request, so no access rule is asked: the controller says itself who may call it.
[Authorize]
[ApiController]
[Route("[controller]")]
public class WeatherForecastController : ControllerBase
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    [HttpGet]
    public IEnumerable<WeatherForecast> Get()
    {
        var rng = new Random();
        return Enumerable.Range(1, 5).Select(
                              index => new WeatherForecast
                              {
                                  Date = DateTime.UtcNow.AddDays(index),
                                  TemperatureC = rng.Next(-20, 55),
                                  Summary = Summaries[rng.Next(Summaries.Length)]
                              }
                          )
                         .ToArray();
    }
}
