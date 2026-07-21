using System.Globalization;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Requests.Reports;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Components.Reports;

public partial class IncomesAndExpensesChartComponent : ComponentBase
{
    #region Properties

    public LineChartOptions Options { get; set; } = new()
    {
        YAxisTicks = 1000,
        LineStrokeWidth = 5,
        ChartPalette = ["#76FF01", Colors.Red.Default]
    };
    public List<ChartSeries<double>> Series { get; set; } = [];
    public List<string> Labels { get; set; } = [];

    #endregion

    #region Services

    [Inject] public IReportHandler Handler { get; set; } = null!;

    [Inject] public ISnackbar Snackbar { get; set; } = null!;

    #endregion
    
    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        var request = new GetIncomesAndExpensesRequest();
        var result = await Handler.GetIncomesAndExpensesReportAsync(request);
        
        if (!result.IsSuccess || result.Data is null)
        {
            Snackbar.Add("Falha ao obter os dados", Severity.Error);
            return;
        }
        
        var incomes = new List<double>();
        var expenses = new List<double>();

        foreach (var item in result.Data)
        {
            incomes.Add((double)item.Incomes);
            expenses.Add(-(double)item.Expenses);
            Labels.Add(GetMonthName(item.Month));
        }

        Series.AddRange(
        [
            new ChartSeries<double> {Name = "Receitas", Data = incomes.ToArray()},
            new ChartSeries<double> {Name = "Saídas", Data = expenses.ToArray()}
        ]);
        
        StateHasChanged();
    }

    private static string GetMonthName(int month)
    => new DateTime(DateTime.Now.Year, month, 1)
        .ToString("MMMM", CultureInfo.CurrentCulture);

    #endregion Overrides
}
