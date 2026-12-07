using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;
using semicolonsBackend.Helpers;
using semicolonsBackend.Helpers.StationMatcher;
using semicolonsBackend.Interfaces;
using semicolonsBackend.Models.PegelModels;
using semicolonsBackend.Models.VersionControlModels;
using semicolonsBackend.Services.DataServices.StationOperationManager;
using semicolonsBackend.Services.DwdServices;
using semicolonsBackend.Services.PathServices;
using semicolonsBackend.Services.PegelServices;
using semicolonsBackend.Services.VersionHistoryServices;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;


namespace SemicolonSociety.View
{
    public partial class MapWindow : Window
    {
        private bool isWebViewReady = false; // WebView2 Status
        private ObservableCollection<VersionEntry> ChangeHistory = new ObservableCollection<VersionEntry>();
        private DetailWindow? currentDetailWindow;
        public Pegelstation.Stations NewStation { get; private set; }
    
        public MapWindow()
        {
            InitializeComponent();
            InitializeAsync();
            MapView.NavigationCompleted += MapView_NavigationCompleted;
            LoadChangeHistory();
           
        }

        

        private async void InitializeAsync()
        {
            // Path to HTML
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Assetsmap.html");
            string uri = "file:///" + path.Replace("\\", "/");

            // WebView2 initialisieren
            await MapView.EnsureCoreWebView2Async();

            // Ereignis abonnieren, das auf Nachrichten aus HTML reagiert
            MapView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;

            // loads HTML into WebView
            MapView.Source = new Uri(uri);

            // Sobald die Seite vollständig geladen ist, Stationen einfügen
            MapView.NavigationCompleted += MapView_NavigationCompleted;
        }

        // After chatting with Gemini about the problem here, I found out 
        // this was actually a race condition, which we just talked about
        // in class. Very cool.
        private static bool isPipelineRunning = false;

        private async void MapView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            isWebViewReady = true;
            // Check if Data Folder exists at start of program
            var paths = new PathService();
            
            if (!Directory.Exists(paths.Extract)) Directory.CreateDirectory(paths.Extract);
                      
            if (!Directory.Exists(paths.PegelStationsFolder))
            {
                if (isPipelineRunning)
                {                   
                    return;
                }
                try
                {
                    isPipelineRunning = true;
                    // Before release: await pipeline.RunFullPipelineTestAsync(paths); -> await pipeline.RunFullPipelineAsync(paths);
                    var pipeline = new FullDwdPipeline(true);
                    await pipeline.RunFullPipelineAsync(paths);

                    var PegelApi = new Pegelstation_API_Service();
                    await PegelApi.get_data_pegel();
                    PegelApi.save_pegel_stations_Json_file(paths);

                    var assigner = new AssignSetToStation();
                    assigner.AssignPegelstationToWeatherStation(paths);

                    MessageBox.Show("Daten erfolgreich geladen!", "Erfolg", MessageBoxButton.OK, MessageBoxImage.Information);                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Fehler beim Laden der Daten:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                // Gemini reminded me to put this here
                finally { isPipelineRunning = false; }
            }

            
        var stations = JSONHandler.JSONtoList(); // get all stations

        // the simplified objects for display on the Leaflet map
        var simplified = JSONHandler.JSONtoList();

        // escape special characters to use JSON in JavaScript code
        string json = JsonConvert.SerializeObject(simplified);
        string escapedJson = json.Replace("\\", "\\\\").Replace("\"", "\\\"");


        // call JavaScript Method addStations -> transfer station data
        string script = $"addStations(JSON.parse(\"{escapedJson}\"))";
        await MapView.ExecuteScriptAsync(script);          
        }

        
        private void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)

        {
            if(!isWebViewReady)
            
                return;
            
            try
            {
                string json = e.WebMessageAsJson;
                var data = JsonConvert.DeserializeObject<MapMessage>(json); 


                // Click Event for opening Detail window
                if (data?.type == "markerClick")
                {
                    // close any existing detail window firs

                    if (currentDetailWindow != null)
                    {
                        currentDetailWindow.Close();
                        currentDetailWindow = null;
                    }
                    currentDetailWindow = new DetailWindow(data.name, data.value);
                    currentDetailWindow.Show();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler beim Empfangen der Nachricht: " + ex.Message);
            }
        }



        // Daten ziehen Button
        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            var loading = new LoadingWindow();
            loading.Show();

            try
            {
                var paths = new PathService();

                var pipeline = new FullDwdPipeline();
                await pipeline.RunFullPipelineAsync(paths);

                var PegelApi = new Pegelstation_API_Service();
                await PegelApi.get_data_pegel();
                PegelApi.save_pegel_stations_Json_file(paths);

                var assigner = new AssignSetToStation();
                assigner.AssignPegelstationToWeatherStation(paths);

                MessageBox.Show("Daten erfolgreich geladen!", "Erfolg", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler beim Laden der Daten:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                loading.Close();
            }
        }

        // Add Station Button
        private async void AddStationButton_Click(object sender, RoutedEventArgs e)
        {
            // open input window
            var addWindow = new AddStationWindow();
            if (addWindow.ShowDialog() == true)
            {
                //new station object with input data
                Pegelstation.Stations neueStation = addWindow.NewStation;

                PathService paths = new PathService();

                var versionService = new VersionHistoryService(
                     new SystemFileReader(),
                     new SystemFileWriter(),
                     new PathService());


                var createStation = new CreateStation(paths, versionService);
                createStation.AddUserStation(neueStation);


                // simplify for transfer to javascript
                var simplified = new
                {
                    Name = neueStation.Longname,
                    Lat = neueStation.Latitude,
                    Lng = neueStation.Longitude,
                    Value = neueStation.Timeseries?.FirstOrDefault()?.CurrentMeasurement?.Value ?? 0,
                    isUserDefined = true // wichtig für Farbunterschiede im Marker!
                };

                // transform to json
                string json = JsonConvert.SerializeObject(simplified);
                string escapedJson = json.Replace("\\", "\\\\").Replace("\"", "\\\"");

                // transfer to HTML
                string script = $"addSingleStation(JSON.parse(\"{escapedJson}\"))";
                await MapView.ExecuteScriptAsync(script);

                LoadChangeHistory();
            }
        }

        // import Data. (formerly known as Load test-data)
        private void importData_Click(object sender, RoutedEventArgs e)
        {

        }


        //ChangeHistory
        // select entry

        private VersionEntry? selectedEntry;

        //selected entry as VersionEntry object
        //enable undo Button whn entry is selected
        private void ChangeHistoryListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            selectedEntry = ChangeHistoryListBox.SelectedItem as VersionEntry;
            undo.IsEnabled = selectedEntry != null;
        }

        //load ChangeHistory
        public void LoadChangeHistory()
        {
            try
            {
                SystemFileReader reader = new SystemFileReader();
                SystemFileWriter writer = new SystemFileWriter();
                var versionService = new VersionHistoryService(reader, writer, new PathService());

                var changes = versionService.GetAllEntries();

                ChangeHistory = new ObservableCollection<VersionEntry>(changes);
                ChangeHistoryListBox.ItemsSource = ChangeHistory;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler beim Laden des Änderungsverlaufs: " + ex.Message);
            }
        }

        // Undo Button
        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            // only if an entry is selected
            if (selectedEntry != null)
            {

                try
                {
                    SystemFileReader reader = new SystemFileReader();
                    SystemFileWriter writer = new SystemFileWriter();
                    var versionService = new VersionHistoryService(reader, writer, new PathService());

                    versionService.UndoChange(selectedEntry);
                    MessageBox.Show("Änderung wurde rückgängig gemacht.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Fehler beim Rückgängigmachen: " + ex.Message);
                }

                // reload ChangeHistory
                LoadChangeHistory();
            }
        }

       
    }

}
