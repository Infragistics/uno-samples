namespace SamplesBrowser.Pages.Maps.GeoMap.DisplayAllImagery;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;
using Infragistics.Portable.Description;
using Infragistics.Controls.Layouts;
using Infragistics.Controls.Description;
using Infragistics.Controls.Maps;
using System;


public sealed partial class Sample : UserControl, INotifyPropertyChanged
{
    public string[] dropDownNames1 { get; } = new string[] { "OpenStreetMaps", "WorldStreetMap (ESRI)", "WorldTopographicMap (ESRI)", "WorldImageryMap (ESRI)", "WorldOceansMap (ESRI)", "WorldNationalGeoMap (ESRI)", "WorldTerrainMap (ESRI)", "WorldLightGrayMap (ESRI)", "WorldShadedReliefMap (ESRI)", "WorldPhysicalMap (ESRI)" };
    public string[] dropDownValues1 { get; } = new string[] { "OpenStreetMaps",
        "https://services.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/World_Topo_Map/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/Ocean_Basemap/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/NatGeo_World_Map/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/World_Terrain_Base/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/Canvas/World_Light_Gray_Base/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/World_Shaded_Relief/MapServer",
        "https://services.arcgisonline.com/ArcGIS/rest/services/World_Physical_Map/MapServer" };

    public Sample()
    {

        this.InitializeComponent();

        DataContext = this;

        this.Loaded += (s, e) => {

        };
    }

    private ComponentRenderer _componentRenderer = null;
    public ComponentRenderer Renderer
    {
        get
        {
            if (this._componentRenderer == null)
            {
                this._componentRenderer = ComponentRendererHelper.CreateRenderer();
                var context = this._componentRenderer.Context;
                PropertyEditorPanelDescriptionModule.Register(context);
                DataChartInteractivityDescriptionModule.Register(context);
                GeographicMapDescriptionModule.Register(context);
                ArcGISOnlineMapImageryDescriptionModule.Register(context);
            }
        return this._componentRenderer;
        }
    }

    public void EditorChangeImagerySource(object sender, PropertyEditorPropertyDescriptionChangedEventArgs args)
    {
        var map = this.map;
        var name = args.NewValue.ToString();
        if (name == "OpenStreetMaps")
        {
            map.BackgroundContent = new OpenStreetMapImagery();
        }
        else
        {
            var imagery = new ArcGISOnlineMapImagery();
            imagery.MapServerUri = name;
            map.BackgroundContent = imagery;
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
