using LiveCharts;
using LiveCharts.Defaults;
using LiveCharts.Wpf;
using Microsoft.AspNetCore.Components.Forms;
using semicolonsBackend.Helpers;                        
using semicolonsBackend.Interfaces;
using semicolonsBackend.Models.DwdModels;
using semicolonsBackend.Models.PegelModels;
using semicolonsBackend.Models.VersionControlModels;
using semicolonsBackend.Services.DataServices.StationOperationManager;
using semicolonsBackend.Services.PathServices;
using semicolonsBackend.Services.VersionHistoryServices;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using Separator = LiveCharts.Wpf.Separator;
using System.Diagnostics;
using System.Reflection;
using semicolonsBackend.Services.DataServices.CustomDataExport;

namespace SemicolonSociety.View
{
    public partial class DetailWindow : Window
    {
        public string StationName { get; }
        private double _oldWL, _oldTemp, _oldPrecip;
        private readonly PathService _paths = new PathService();
        private readonly EditStation_cs _editor;
        private readonly CustomDataExporter _exporter = new CustomDataExporter();



        // Data for charts
        private readonly List<ObservablePoint> _tempPoints = new();
        private readonly List<ObservablePoint> _precipPoints = new();

        public DetailWindow(string stationName, double waterLevel)
        {
            InitializeComponent();

            // put station name up top and show initial water level
            StationName = stationName;
            StationNameTextBlock.Text = stationName;
            WaterLevelTextBox.Text = waterLevel.ToString("F2");
            _oldWL = waterLevel;



            // load the latest timestamp and weather values
            LoadTimestampAndCurrentData();

            // grab full history for charts
            LoadDwdMeasurements();

            // set up the editor service for saving
            // ChatGPT start: instantiate our one service to handle both save and delete
            _editor = new EditStation_cs(
                _paths,
                new SystemFileReader(),
                new SystemFileWriter()
            );
            // ChatGPT end

            




        }
        //// ChatGPT start: method to load timestamp and weather
        private void LoadTimestampAndCurrentData()
        {
            var pegJson = File.ReadAllText(_paths.PegelStationsJSON);
            var pegArr = JsonNode.Parse(pegJson)!.AsArray();
            var pegObj = pegArr.First(n => n["shortname"]!.GetValue<string>() == StationName)!;

            // timestamp from the JSON or now if missing
            var tsArr = pegObj["timeseries"]!.AsArray();
            var tsVal = tsArr.Count > 0
                        ? tsArr[0]!["currentMeasurement"]!["timestamp"]!.GetValue<DateTime>()
                        : DateTime.Now;
            TimestampTextBox.Text = tsVal.ToString("g");

            // get latest temp and precip from DWD file
            double curTemp = 0, curPre = 0;
            if (pegObj["WeatherStationId"] is JsonNode wsNode)
            {
                var wsid = wsNode.GetValue<string>()!.PadLeft(5, '0');
                var file = Path.Combine(_paths.DwdStations, $"station_{wsid}.json");
                if (File.Exists(file))
                {
                    var dwdRoot = JsonNode.Parse(File.ReadAllText(file))!;
                    var meas = dwdRoot["Measurements"]!.AsArray();
                    if (meas.Count > 0)
                    {
                        var last = meas.Last()!;
                        curTemp = last["Temperature"]!.GetValue<double>();
                        curPre = last["Precipitation"]!.GetValue<double>();
                    }
                }
            }
            // ChatGPT end

            // show those in the boxes
            TemperatureTextBox.Text = curTemp.ToString("F1");
            PrecipitationTextBox.Text = curPre.ToString("F1");
            _oldTemp = curTemp;
            _oldPrecip = curPre;
        }

        // load all DWD measurements into lists to feed charts
        private void LoadDwdMeasurements()
        {
            var pegJson = File.ReadAllText(_paths.PegelStationsJSON);
            var pegArr = JsonNode.Parse(pegJson)!.AsArray();
            var pegObj = pegArr.First(n => n["shortname"]!.GetValue<string>() == StationName)!;

            if (pegObj["WeatherStationId"] is JsonNode wsNode)
            {
                var wsid = wsNode.GetValue<string>()!.PadLeft(5, '0');
                var file = Path.Combine(_paths.DwdStations, $"station_{wsid}.json");
                if (!File.Exists(file)) return;

                var dwdRoot = JsonNode.Parse(File.ReadAllText(file))!;
                var meas = dwdRoot["Measurements"]!.AsArray();
                foreach (var e in meas)
                {
                    var dt = e["Date"]!.GetValue<DateTime>();
                    var x = dt.ToOADate();
                    _tempPoints.Add(new ObservablePoint(x, e["Temperature"]!.GetValue<double>()));
                    _precipPoints.Add(new ObservablePoint(x, e["Precipitation"]!.GetValue<double>()));
                }
            }
        }


        // show and configure the temp chart
        private void SetupTempChart()
        {
            TempPeriodComboBox.Visibility = Visibility.Visible;
            TempChart.Visibility = Visibility.Visible;

            TempChart.AxisX.Clear();
            TempChart.AxisX.Add(new Axis
            {
                Title = "Datum",
                LabelFormatter = v => DateTime.FromOADate(v).ToString("dd.MM.yyyy"),
                Separator = new LiveCharts.Wpf.Separator { Step = 1 }
            });
            TempChart.AxisY.Clear();
            TempChart.AxisY.Add(new Axis { Title = "Temperatur (°C)" });
            UpdateTempSeries(7);
        }

        // show and configure the precipitation chart
        private void SetupPrecipChart()
        {
            PrecipPeriodComboBox.Visibility = Visibility.Visible;
            PrecipChart.Visibility = Visibility.Visible;

            PrecipChart.AxisX.Clear();
            PrecipChart.AxisX.Add(new Axis
            {
                Title = "Datum",
                LabelFormatter = v => DateTime.FromOADate(v).ToString("dd.MM.yyyy"),
                Separator = new LiveCharts.Wpf.Separator { Step = 1 }
            });
            PrecipChart.AxisY.Clear();
            PrecipChart.AxisY.Add(new Axis { Title = "Niederschlag (mm)" });
            UpdatePrecipSeries(7);
        }


        // user clicks "Wetterverlauf anzeigen"
        private void ShowTempButton_Click(object sender, RoutedEventArgs e)
        {
            if (TempChart.Visibility != Visibility.Visible)
            {
                TempPeriodComboBox.Visibility = Visibility.Visible;
                TempChart.Visibility = Visibility.Visible;
                SetupTempChart();
            }
        }

        // user clicks "Niederschlagsverlauf anzeigen"
        private void ShowPrecipButton_Click(object sender, RoutedEventArgs e)
        {
            if (PrecipChart.Visibility != Visibility.Visible)
            {
                PrecipPeriodComboBox.Visibility = Visibility.Visible;
                PrecipChart.Visibility = Visibility.Visible;
                SetupPrecipChart();
            }
        }

        // handle user changing the period dropdown for temp
        private void TempPeriodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TempPeriodComboBox.SelectedItem is ComboBoxItem itm && int.TryParse(itm.Tag.ToString(), out var days))
                UpdateTempSeries(days);
        }


        // same for precip
        private void PrecipPeriodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PrecipPeriodComboBox.SelectedItem is ComboBoxItem itm && int.TryParse(itm.Tag.ToString(), out var days))
                UpdatePrecipSeries(days);
        }

        // blow away the temp series, add only the points in last days
        private void UpdateTempSeries(int days)
        {
            var cutoff = DateTime.Now.AddDays(-days).ToOADate();
            var pts = _tempPoints.Where(p => p.X >= cutoff).ToList();
            TempChart.Series = new SeriesCollection
            {
                new LineSeries
                {
                    Title             = $"Temp – letzte {days} Tage",
                    Values            = new ChartValues<ObservablePoint>(pts),
                    PointGeometrySize = 4,
                    StrokeThickness   = 2,
                    Fill              = System.Windows.Media.Brushes.Transparent
                }
            };
        }


        // same logic for precip
        private void UpdatePrecipSeries(int days)
        {
            var cutoff = DateTime.Now.AddDays(-days).ToOADate();
            var pts = _precipPoints.Where(p => p.X >= cutoff).ToList();
            PrecipChart.Series = new SeriesCollection
            {
                new LineSeries
                {
                    Title             = $"Niederschlag – letzte {days} Tage",
                    Values            = new ChartValues<ObservablePoint>(pts),
                    PointGeometrySize = 4,
                    StrokeThickness   = 2,
                    Fill              = System.Windows.Media.Brushes.Transparent
                }
            };
        }


        // ChatGPT start: save changes to backend & UI
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            
            if (!double.TryParse(WaterLevelTextBox.Text, out var nw)
             || !double.TryParse(TemperatureTextBox.Text, out var nt)
             || !double.TryParse(PrecipitationTextBox.Text, out var np))
            {
                MessageBox.Show("Ungültiger Wert! Nur Zahlen erlaubt.", "Fehler",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            
            if (nw != _oldWL || nt != _oldTemp || np != _oldPrecip)
            {
                
                _editor.SaveStationEdits(StationName, nw, nt, np);

                
                _oldWL = nw;
                _oldTemp = nt;
                _oldPrecip = np;

                WaterLevelTextBox.Text = nw.ToString("F2");
                TemperatureTextBox.Text = nt.ToString("F1");
                PrecipitationTextBox.Text = np.ToString("F1");
                LoadTimestampAndCurrentData();

                
                if (Owner is MapWindow mw)
                    mw.LoadChangeHistory();

                MessageBox.Show("Änderungen gespeichert.", "Erfolg",
                                MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Keine Änderungen festgestellt.", "Info",
                                MessageBoxButton.OK, MessageBoxImage.Information);
            }

            
            Close();//ChatGPT end
        }


        // delete station and shut down application
        private void DeleteStationButton_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(
                $"Möchten Sie die Station „{StationName}“ wirklich löschen? Die App wird nach dem Löschen geschlossen.",
                "Station löschen",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );
            if (answer != MessageBoxResult.Yes) return;

            try
            {
                // ChatGPT start: call our backend edit service to remove by name
                bool ok = _editor.DeleteStation(StationName);
                // ChatGPT end

                if (!ok)
                {
                    MessageBox.Show("Station not found in JSON.", "Error",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // shutdown application because it dont show directly in runtime
                if (Owner is MapWindow mapWin)
                {
                    MessageBox.Show("Station erfolgreich gelöscht.", "Erfolg",
                               MessageBoxButton.OK, MessageBoxImage.Information);
                }
                Application.Current.Shutdown();


                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fehler beim Löschen: {ex.Message}", "Fehler",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();

        // ChatGPT start: Export station as CSV
        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // JSON der Pegelstationen laden
                var pegJson = File.ReadAllText(_paths.PegelStationsJSON);
                var pegArr = JsonNode.Parse(pegJson)!.AsArray();
                var pegObj = pegArr.First(n => n["shortname"]!.GetValue<string>() == StationName)!;

                // Pegelstation deserialisieren
                var station = JsonSerializer.Deserialize<Pegelstation.Stations>(pegObj!)!;

                // Export ausführen
                var result = _exporter.ExportCustomDataToCSV(pegObj, station);

                MessageBox.Show($"CSV exportiert nach:\n{result}", "Erfolg", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fehler beim Export:\n{ex.Message}", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ChatGPT end

        // ChatGPT start: Export station as XAML
        private void ExportXamlButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // JSON der Pegelstationen laden
                var pegJson = File.ReadAllText(_paths.PegelStationsJSON);
                var pegArr = JsonNode.Parse(pegJson)!.AsArray();
                var pegObj = pegArr.First(n => n["shortname"]!.GetValue<string>() == StationName)!;
                var exporter = new CustomDataExporter();


                // Pegelstation deserialisieren
                var station = JsonSerializer.Deserialize<Pegelstation.Stations>(pegObj!)!;

                // Export ausführen
                string xmlPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"{StationName}_export.xml");
                string xmlHint = $"Exportiert am {DateTime.Now:yyyy-MM-dd HH:mm}";

                exporter.ExportCustomDataToXML(/*xmlPath, xmlHint, _paths.PegelStationsJSON,*/ station);



                MessageBox.Show("XML-Datei erfolgreich exportiert.", "Erfolg", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fehler beim Export:\n{ex.Message}", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ChatGPT end

    }



}
