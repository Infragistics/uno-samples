namespace SamplesBrowser.Pages.Maps.GeoMap.MarkerTemplate;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;
using System.Globalization;
using Infragistics.Portable.Components.Data;
using Windows.UI;
using PortableDataTemplate = Infragistics.Portable.Components.Data.DataTemplate;


public sealed partial class Sample : UserControl, INotifyPropertyChanged
{
    // How many countries get a badge. The badges are wide, so showing every country would bury the
    // world view; the most populous ones give a readable map that is still worth comparing.
    private const int CountryCount = 30;

    public Sample()
    {

        this.InitializeComponent();

        DataContext = this;

        this.Loaded += (s, e) => {

        };
    }

    private WorldCountries _worldCountries = null;
    public WorldCountries WorldCountries
    {
        get
        {
            if (_worldCountries == null)
            {
                // Keep the most populous countries, then put them smallest first: markers are drawn
                // in item order, so where badges overlap the more populous country's is on top.
                _worldCountries = new WorldCountries();
                _worldCountries.Sort((a, b) => b.Population.CompareTo(a.Population));
                if (_worldCountries.Count > CountryCount)
                {
                    _worldCountries.RemoveRange(CountryCount, _worldCountries.Count - CountryCount);
                }
                _worldCountries.Reverse();
            }
            return _worldCountries;
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;
    private void OnPropertyChanged(string propertyName)
    {
        PropertyChangedEventHandler handler = PropertyChanged;
        if (handler != null)
        {
            handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

// Draws each country as a pill-shaped badge centred on it: the ISO code on the accent colour, and
// the population in short form beside it on white.
//
// The map draws its markers immediate mode, so a marker template is the portable render-callback
// template (Measure says how big the marker is, Render draws it at XPosition, YPosition) rather than
// a XAML DataTemplate. Deriving from it gives the template a parameterless constructor, so it can be
// declared as a resource in the markup and handed to the series there, like any other template.
public class CountryPopulationMarkerTemplate : PortableDataTemplate
{
    private const double BadgeHeight = 20;
    private const double SegmentPadding = 7;
    private const double FontSize = 11;

    private static readonly RendererFont CodeFont = new RendererFont("Segoe UI", FontSize, "bold", "normal");
    private static readonly RendererFont ValueFont = new RendererFont("Segoe UI", FontSize, "normal", "normal");
    private static readonly RendererBrush White = RendererBrush.FromArgb(255, 255, 255, 255);

    public CountryPopulationMarkerTemplate()
    {
        Measure = info =>
        {
            var item = info.RendererData?.Item as WorldCountriesItem;
            var renderer = info.Renderer;
            if (item == null || renderer == null)
            {
                info.Width = BadgeHeight;
                info.Height = BadgeHeight;
                return;
            }
            var size = MeasureBadge(renderer, item);
            info.Width = size.CodeWidth + size.ValueWidth;
            info.Height = BadgeHeight;
        };

        Render = info =>
        {
            var renderer = info.Renderer;
            var data = info.RendererData;
            var item = data?.Item as WorldCountriesItem;
            if (renderer == null || item == null)
            {
                return;
            }

            var size = MeasureBadge(renderer, item);
            double width = size.CodeWidth + size.ValueWidth;
            double left = info.XPosition - width / 2;
            double top = info.YPosition - BadgeHeight / 2;
            double radius = BadgeHeight / 2;

            // During the hit-test pass the map identifies markers by colour, so the whole badge is
            // filled with the item brush it hands us, and nothing else is drawn.
            if (info.IsHitTestRender)
            {
                if (data.ItemBrush != null)
                {
                    renderer.RenderPath(Badge(left, top, width, radius, radius, data.ItemBrush, data.ItemBrush, 0));
                }
                return;
            }

            var accent = RendererBrush.FromArgb(AccentColor.A, AccentColor.R, AccentColor.G, AccentColor.B);

            // The white body with an accent outline, then the accent half over its left end, rounded
            // on the outside and square where it meets the population.
            renderer.RenderPath(Badge(left, top, width, radius, radius, White, accent, 1));
            renderer.RenderPath(Badge(left, top, size.CodeWidth, radius, 0, accent, accent, 0));

            double textTop = top + (BadgeHeight - FontSize * 1.35) / 2;

            renderer.SetFont(CodeFont);
            renderer.RenderTextBlock(new RendererTextBlock
            {
                Text = item.Code,
                Fill = White,
                CanvasLeft = left + SegmentPadding,
                CanvasTop = textTop,
            });

            renderer.SetFont(ValueFont);
            renderer.RenderTextBlock(new RendererTextBlock
            {
                Text = FormatPopulation(item.Population),
                Fill = accent,
                CanvasLeft = left + size.CodeWidth + SegmentPadding,
                CanvasTop = textTop,
            });
        };
    }

    // The colour of the code half, the outline and the population text.
    public Color AccentColor { get; set; } = Color.FromArgb(255, 0x7D, 0x73, 0xE6);

    private static (double CodeWidth, double ValueWidth) MeasureBadge(IGraphicsRenderer renderer, WorldCountriesItem item)
    {
        renderer.SetFont(CodeFont);
        double codeWidth = renderer.MeasureTextWidth(item.Code ?? string.Empty) + SegmentPadding * 2;
        renderer.SetFont(ValueFont);
        double valueWidth = renderer.MeasureTextWidth(FormatPopulation(item.Population)) + SegmentPadding * 2;
        return (codeWidth, valueWidth);
    }

    // A rectangle whose left and right ends are rounded by their own radius, so the same shape gives
    // the whole pill and its square-ended left half. Written as path data with arcs: the renderer's
    // rectangle geometry does not round its corners.
    private static RendererPath Badge(double left, double top, double width, double leftRadius,
        double rightRadius, RendererBrush fill, RendererBrush stroke, double strokeThickness)
    {
        double right = left + width;
        double bottom = top + BadgeHeight;
        string path = string.Format(CultureInfo.InvariantCulture,
            "M {0},{1} L {2},{1} A {3},{3} 0 0 1 {4},{5} L {4},{6} A {3},{3} 0 0 1 {2},{7} " +
            "L {0},{7} A {8},{8} 0 0 1 {9},{10} L {9},{11} A {8},{8} 0 0 1 {0},{1} Z",
            left + leftRadius, top, right - rightRadius, rightRadius, right, top + rightRadius,
            bottom - rightRadius, bottom, leftRadius, left, bottom - leftRadius, top + leftRadius);
        return new RendererPath
        {
            Data = RendererGeometry.Parse(path),
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeThickness,
        };
    }

    // 1379302771 reads as 1.38B and 326625791 as 326.6M: enough to compare countries at a glance.
    private static string FormatPopulation(double population)
    {
        if (population >= 1e9)
        {
            return (population / 1e9).ToString("0.##", CultureInfo.CurrentCulture) + "B";
        }
        if (population >= 1e6)
        {
            return (population / 1e6).ToString("0.#", CultureInfo.CurrentCulture) + "M";
        }
        if (population >= 1e3)
        {
            return (population / 1e3).ToString("0.#", CultureInfo.CurrentCulture) + "K";
        }
        return population.ToString("0", CultureInfo.CurrentCulture);
    }
}
