using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using SemicolonSociety;
using semicolonsBackend.Models.PegelModels;
using semicolonsBackend.Models;

namespace SemicolonSociety.View
{
    /// <summary>
    /// Interaktionslogik für AddStationWindow.xaml
    /// </summary>
    public partial class AddStationWindow : Window
   
        {
            public Pegelstation.Stations NewStation { get; private set; }

            public AddStationWindow()
            {
                InitializeComponent();
            }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var name = NameBox.Text;
                double lat = double.Parse(LatBox.Text);
                double lng = double.Parse(LngBox.Text);
                double value = double.Parse(ValueBox.Text);

                NewStation = new Pegelstation.Stations
                {
                    Uuid = Guid.NewGuid(),
                    Shortname = name,
                    Longname = name,
                    Latitude = lat,
                    Longitude = lng,
                    Timeseries = new List<Pegelstation.Timesery>
            {
                new Pegelstation.Timesery
                {
                    Shortname = "W",
                    Longname = "Benutzerdefiniert",
                    Unit = "cm",
                    Equidistance = 0,
                    CurrentMeasurement = new Pegelstation.CurrentMeasurement
                    {
                        Timestamp = DateTime.Now,
                        Value = value,
                        StateMnwMhw = "unknown",
                        StateNswHsw = "unknown"
                    }
                }
            }
                };

                this.DialogResult = true;
                this.Close();
            }
            catch
            {
                MessageBox.Show("Bitte gültige Daten eingeben!");
            }
        }


        private void cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();

        }
    }
    }


