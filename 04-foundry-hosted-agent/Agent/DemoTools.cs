using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.AI;

internal static class DemoTools
{
    // Esta fuente permite observar las llamadas a herramientas junto con la actividad del modelo.
    public const string TelemetrySource = "CafeLima.Agent";
    private static readonly ActivitySource Activities = new(TelemetrySource);

    // Catalogo ficticio e inmutable: cotizar no modifica las existencias.
    private static readonly Product[] Products =
    [
        new("EMPANADA", "Empanada", 8m, 20),
        new("SANDWICH", "Sandwich", 12m, 10),
        new("CAFE", "Cafe", 6m, 15),
        new("TORTA", "Porcion de torta", 10m, 0)
    ];

    // Las descripciones y los parametros permiten al modelo elegir e invocar cada funcion.
    public static IList<AITool> Create() =>
    [
        AIFunctionFactory.Create(GetMenu),
        AIFunctionFactory.Create(GetStock),
        AIFunctionFactory.Create(QuoteOrder)
    ];

    // Entregamos productos y precios; el stock se consulta con su herramienta correspondiente.
    [Description("Consulta el menu de Cafe Lima: codigos, nombres y precios en PEN.")]
    private static object GetMenu()
    {
        using var activity = Activities.StartActivity(nameof(GetMenu));
        return Products.Select(p => new { p.Code, p.Name, p.Price, Currency = "PEN" }).ToArray();
    }

    // Distinguimos un producto inexistente de uno agotado; ninguno permite confirmar disponibilidad.
    [Description("Consulta las existencias de un producto por su codigo del menu. No reserva unidades.")]
    private static object GetStock([Description("Codigo del menu, por ejemplo EMPANADA.")] string productCode)
    {
        using var activity = Activities.StartActivity(nameof(GetStock));
        var product = Find(productCode);
        if (product is null) return new { Status = "unknown_product" };
        return new { Status = product.Stock == 0 ? "out_of_stock" : "available", product.Code, product.Stock };
    }

    // Validamos los datos antes de calcular; el LLM no decide precios ni disponibilidad.
    [Description("Calcula una cotizacion en PEN y valida cantidad, stock y presupuesto. No realiza compras.")]
    private static object QuoteOrder(
        [Description("Codigo obtenido del menu.")] string productCode,
        [Description("Cantidad entera solicitada por el cliente, de 1 a 100.")] int quantity,
        [Description("Presupuesto en soles; null si no fue indicado.")] decimal? budget = null)
    {
        using var activity = Activities.StartActivity(nameof(QuoteOrder));
        if (quantity is <= 0 or > 100) return new { Status = "invalid_quantity" };
        if (budget < 0) return new { Status = "invalid_budget" };
        var product = Find(productCode);
        if (product is null) return new { Status = "unknown_product" };
        if (product.Stock < quantity)
            return new { Status = product.Stock == 0 ? "out_of_stock" : "insufficient_stock", product.Stock };

        // Usamos decimal para el importe y comprobamos el presupuesto sin modificar el inventario.
        var total = product.Price * quantity;
        bool? inBudget = budget.HasValue ? total <= budget.Value : null;
        return new
        {
            Status = inBudget == false ? "over_budget" : "quoted",
            product.Code, Quantity = quantity, UnitPrice = product.Price, Total = total,
            Currency = "PEN", InBudget = inBudget
        };
    }

    // Normalizamos el codigo para aceptar diferencias de mayusculas o espacios.
    private static Product? Find(string? code) =>
        Products.FirstOrDefault(p => p.Code.Equals(code?.Trim(), StringComparison.OrdinalIgnoreCase));

    // Agrupamos los datos del ejemplo en un registro pequeno, sin una biblioteca adicional.
    private sealed record Product(string Code, string Name, decimal Price, int Stock);
}
