using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CarPartShop.Backend.Data;

namespace CarPartShop.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VehicleController : ControllerBase
{
    private static readonly Dictionary<string, string> WmiMakeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["WVW"] = "Volkswagen",
        ["WVG"] = "Volkswagen",
        ["WV1"] = "Volkswagen",
        ["WV2"] = "Volkswagen",
        ["3VW"] = "Volkswagen",
        ["WAU"] = "Audi",
        ["WUA"] = "Audi",
        ["TRU"] = "Audi",
        ["WBA"] = "BMW",
        ["WBS"] = "BMW",
        ["WBX"] = "BMW",
        ["WBY"] = "BMW",
        ["WDB"] = "Mercedes-Benz",
        ["WDD"] = "Mercedes-Benz",
        ["WDC"] = "Mercedes-Benz",
        ["W1K"] = "Mercedes-Benz",
        ["W1N"] = "Mercedes-Benz",
        ["TMB"] = "Skoda",
        ["VSS"] = "Seat",
        ["WF0"] = "Ford",
        ["SB1"] = "Toyota",
        ["JTD"] = "Toyota",
        ["JT1"] = "Toyota",
        ["NMT"] = "Toyota",
        ["JHM"] = "Honda",
        ["SHH"] = "Honda",
        ["VF3"] = "Peugeot",
        ["YV1"] = "Volvo",
        ["WP0"] = "Porsche",
        ["WP1"] = "Porsche",
        ["W0L"] = "Opel",
        ["W0V"] = "Opel",
        ["VF1"] = "Renault",
        ["TMA"] = "Hyundai",
        ["KMH"] = "Hyundai",
        ["U5Y"] = "Kia",
        ["KNA"] = "Kia",
        ["JMZ"] = "Mazda"
    };

    private static readonly Dictionary<char, int> VinYearMap = new()
    {
        ['5'] = 2005, ['6'] = 2006, ['7'] = 2007, ['8'] = 2008, ['9'] = 2009,
        ['A'] = 2010, ['B'] = 2011, ['C'] = 2012, ['D'] = 2013, ['E'] = 2014,
        ['F'] = 2015, ['G'] = 2016, ['H'] = 2017, ['J'] = 2018, ['K'] = 2019,
        ['L'] = 2020, ['M'] = 2021, ['N'] = 2022, ['P'] = 2023, ['R'] = 2024,
        ['S'] = 2025
    };

    private readonly ShopDbContext _dbContext;

    public VehicleController(ShopDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("makes")]
    public async Task<IActionResult> GetMakes()
    {
        var allVehicles = await _dbContext.Vehicles.Select(v => v.Make).ToListAsync();
        var makes = allVehicles
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Ok(makes);
    }

    [HttpGet("models")]
    public async Task<IActionResult> GetModels([FromQuery] string make)
    {
        if (string.IsNullOrWhiteSpace(make))
        {
            return BadRequest(new { message = "Parametr 'make' jest wymagany." });
        }

        var makeTrimmed = make.Trim();
        var allVehicles = await _dbContext.Vehicles.ToListAsync();
        var models = allVehicles
            .Where(v => v.Make.Equals(makeTrimmed, StringComparison.OrdinalIgnoreCase))
            .Select(v => v.Model)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Ok(models);
    }

    [HttpGet("years")]
    public async Task<IActionResult> GetYears([FromQuery] string make, [FromQuery] string? model)
    {
        if (string.IsNullOrWhiteSpace(make))
        {
            return BadRequest(new { message = "Parametr 'make' jest wymagany." });
        }

        var makeTrimmed = make.Trim();
        var modelTrimmed = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
        var allVehicles = await _dbContext.Vehicles.ToListAsync();

        var vehicleRanges = allVehicles
            .Where(v => v.Make.Equals(makeTrimmed, StringComparison.OrdinalIgnoreCase) &&
                        (modelTrimmed == null || v.Model.Equals(modelTrimmed, StringComparison.OrdinalIgnoreCase)))
            .Select(v => new { v.YearFrom, v.YearTo })
            .ToList();

        var years = new HashSet<int>();
        foreach (var r in vehicleRanges)
        {
            var start = r.YearFrom > 1980 ? r.YearFrom : 2000;
            var end = r.YearTo >= start ? r.YearTo : 2025;
            for (var y = start; y <= end; y++)
            {
                years.Add(y);
            }
        }

        return Ok(years.OrderByDescending(y => y).ToList());
    }

    [HttpGet("vin/{vin}")]
    public async Task<IActionResult> DecodeVin(string vin)
    {
        var normalized = (vin ?? "").Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
        if (normalized.Length != 17 || !Regex.IsMatch(normalized, @"^[A-HJ-NPR-Z0-9]{17}$"))
        {
            return BadRequest(new
            {
                valid = false,
                message = "Numer VIN musi składać się z dokładnie 17 znaków alfanumerycznych (bez liter I, O, Q)."
            });
        }

        var wmi = normalized[..3];
        var vds = normalized.Substring(3, 6);
        var yearChar = normalized[9];

        if (!WmiMakeMap.TryGetValue(wmi, out var detectedMake))
        {
            return NotFound(new
            {
                valid = false,
                vin = normalized,
                wmi,
                message = $"Nie rozpoznano kodu producenta WMI '{wmi}' w katalogu europejskim/azjatyckim."
            });
        }

        var detectedYear = VinYearMap.TryGetValue(yearChar, out var yr) ? yr : 2018;
        var allVehicles = await _dbContext.Vehicles.ToListAsync();
        var candidates = allVehicles
            .Where(v => v.Make.Equals(detectedMake, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Match specific VDS hints for popular models before falling back to year range match
        string? vdsHint = vds switch
        {
            var s when s.Contains("AUZ") || s.StartsWith("ZZZAU") || s.Contains("5G") => "Golf",
            var s when s.Contains("3C") => "Passat",
            var s when s.Contains("8V") => "A3",
            var s when s.Contains("8K") || s.Contains("8W") => "A4",
            var s when s.Contains("3A") || s.Contains("3B") || s.Contains("8E") => "Seria 3",
            var s when s.Contains("5A") => "Seria 5",
            var s when s.Contains("5E") || s.Contains("NE") => "Octavia",
            _ => null
        };

        var matchedVehicle = (vdsHint != null
                ? candidates.FirstOrDefault(v => v.Model.Contains(vdsHint, StringComparison.OrdinalIgnoreCase) && detectedYear >= v.YearFrom && detectedYear <= v.YearTo)
                  ?? candidates.FirstOrDefault(v => v.Model.Contains(vdsHint, StringComparison.OrdinalIgnoreCase))
                : null)
            ?? candidates.FirstOrDefault(v => detectedYear >= v.YearFrom && detectedYear <= v.YearTo)
            ?? candidates.FirstOrDefault();

        var modelName = matchedVehicle?.Model ?? "Wszystkie modele";
        if (matchedVehicle != null && (detectedYear < matchedVehicle.YearFrom || detectedYear > matchedVehicle.YearTo))
        {
            detectedYear = Math.Clamp(detectedYear, matchedVehicle.YearFrom, matchedVehicle.YearTo);
        }

        return Ok(new
        {
            valid = true,
            vin = normalized,
            wmi,
            vds,
            make = detectedMake,
            model = modelName,
            year = detectedYear,
            summary = $"{detectedMake} {modelName} ({detectedYear})"
        });
    }

    [HttpGet("sample-vins")]
    public IActionResult GetSampleVins()
    {
        return Ok(new[]
        {
            new { vin = "WVWZZZAUZJW123456", label = "VW Golf VII (2018)" },
            new { vin = "WAUZZZ8W5JA654321", label = "Audi A4 B9 (2018)" },
            new { vin = "WBA3B11050F789012", label = "BMW Seria 3 F30 (2015)" },
            new { vin = "TMBJJ7NE9J0112233", label = "Skoda Octavia III (2018)" }
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var vehicles = await _dbContext.Vehicles
            .OrderBy(v => v.Make)
            .ThenBy(v => v.Model)
            .Select(v => new
            {
                v.Id,
                v.Make,
                v.Model,
                v.YearFrom,
                v.YearTo
            })
            .ToListAsync();

        return Ok(vehicles);
    }
}
