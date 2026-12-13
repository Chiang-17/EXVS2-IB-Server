using MudBlazor;
using WebUIInfinite.Shared.Dto.Common;
using WebUIInfinite.Shared.Dto.Usage;

namespace WebUIInfinite.Client.Context.Usage;

public class MobileSuitUsageContext
{
    public List<MobileSuit> AggregetedMobileSuits { get; set; } = new();
    public int[] TablePageSizeOptions { get; set; }= { 25, 50, 100 };
    public List<BurstUsageDto> BurstUsages { get; set; } = new();
    public string[] BurstChartLabels = ["Extend", "Fighting", "Shooting"];
    private static readonly string[] BurstColors = ["#00FF00", "#FF0000", "#0000FF"];
    public ChartOptions BurstPieChartOptions { get; set; } = new()
    {
        ChartPalette = [.. BurstColors]
    };
    public double[] BurstPieChartData { get; set; } = [0, 0, 0];
    public ChartOptions BurstBarChartOptions { get; set; } = new()
    {
        ShowLegend = false,
        ShowLegendLabels = false,
        ChartPalette = ["#000000", .. BurstColors, "#000000"]
    };
    public string[] BurstBarChartXAxisLabels { get; set; }= { "", "Extend", "Fighting", "Shooting", "" };
    public List<ChartSeries> BurstBarChartData = new()
    {
        new ChartSeries() { Name = "", Data = new double[] { 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "Extend", Data = new double[] { 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "Fighting", Data = new double[] { 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "Shooting", Data = new double[] { 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "", Data = new double[] { 0, 0, 0, 0, 0} }
    };
    
    public double[] CostChartData { get; set; } = [0, 0, 0, 0];
    public double[] CostWinData { get; set; } = [0, 0, 0, 0];
    public string[] CostChartLabels = ["1500", "2000", "2500", "3000"];
    public ChartOptions CostPieChartOptions { get; set; } = new()
    {
        ChartPalette = ["#99ff00", "#fff11d", "#ff8900", "#f7003a"]
    };
    
    public ChartOptions CostBarChartOptions { get; set; } = new()
    {
        ShowLegend = false,
        ShowLegendLabels = false,
        ChartPalette = ["#000000", "#99ff00", "#fff11d", "#ff8900", "#f7003a", "#000000"]
    };
    public string[] CostBarChartXAxisLabels { get; set; }= { "", "1500", "2000", "2500", "3000", "" };
    public List<ChartSeries> CostBarChartData = new()
    {
        new ChartSeries() { Name = "", Data = new double[] { 0, 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "1500", Data = new double[] { 0, 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "2000", Data = new double[] { 0, 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "2500", Data = new double[] { 0, 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "3000", Data = new double[] { 0, 0, 0, 0, 0, 0} },
        new ChartSeries() { Name = "", Data = new double[] { 0, 0, 0, 0, 0, 0} }
    };
}
