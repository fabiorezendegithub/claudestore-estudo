using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Requests.Reports;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Components.Reports;

public partial class ExpensesByCategoryChartComponent : ComponentBase
{
    #region Properties

    public ChartOptions Options { get; set; } = new()
    {
        ShowLegend = false,
        ChartPalette =
        [
            Colors.Red.Accent4,
            Colors.Orange.Accent4,
            Colors.DeepOrange.Accent3,
            Colors.Purple.Accent2,
            Colors.Cyan.Accent4,
            Colors.Lime.Accent4
        ]
    };
    public double[] Data { get; set; } = [];
    public List<ChartSeries<double>> Series { get; set; } = [];
    public string[] Labels { get; set; } = [];
    public bool IsLoading { get; set; } = true;

    #endregion

    #region Services

    [Inject] public IReportHandler Handler { get; set; } = null!;

    [Inject] public ISnackbar Snackbar { get; set; } = null!;

    #endregion
    
    #region Overrides

    protected override async Task OnInitializedAsync()
    {
        await GetExpensesByCategoryAsync();
    }

    private async Task GetExpensesByCategoryAsync()
    {
        try
        {
            var request = new GetExpensesByCategoryRequest();
            var result = await Handler.GetExpensesByCategoryReportAsync(request);

            if (!result.IsSuccess || result.Data is null)
            {
                Snackbar.Add("Falha ao obter os dados", Severity.Error);
                return;
            }

            var items = result.Data
                .Where(item => item.Expenses != 0)
                .ToList();

            Labels = items
                .Select(item => $"{item.Category} ({Math.Abs(item.Expenses):C})")
                .ToArray();

            Data = items
                .Select(item => Math.Abs((double)item.Expenses))
                .ToArray();

            Series =
            [
                new ChartSeries<double>
                {
                    Name = "Despesas",
                    Data = Data
                }
            ];
        }
        finally
        {
            IsLoading = false;
        }
    }

    #endregion Overrides
}
