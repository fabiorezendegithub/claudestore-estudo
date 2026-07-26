using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Requests.Reports;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace ClaudeStore.Web.Components.Reports;

public partial class IncomesByCategoryChartComponent : ComponentBase
{
    #region Properties

    public ChartOptions Options { get; set; } = new()
    {
        ShowLegend = false,
        ChartPalette =
        [
            Colors.Green.Accent4,
            Colors.Blue.Accent3,
            Colors.DeepPurple.Accent2,
            Colors.Teal.Accent4,
            Colors.Amber.Accent4,
            Colors.Pink.Accent2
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
        await GetIncomesByCategoryAsync();
    }

    private async Task GetIncomesByCategoryAsync()
    {
        try
        {
            var request = new GetIncomesByCategoryRequest();
            var result = await Handler.GetIncomesByCategoryReportAsync(request);

            if (!result.IsSuccess || result.Data is null)
            {
                Snackbar.Add("Falha ao obter os dados", Severity.Error);
                return;
            }

            var items = result.Data
                .Where(item => item.Incomes != 0)
                .ToList();

            Labels = items
                .Select(item => $"{item.Category} ({item.Incomes:C})")
                .ToArray();

            Data = items
                .Select(item => Math.Abs((double)item.Incomes))
                .ToArray();

            Series =
            [
                new ChartSeries<double>
                {
                    Name = "Entradas",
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
