using C1.Chart;
using C1.WPF.Chart;
using C1.WPF.Chart.Palettes;
using FlexChartExplorer.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FlexChartExplorer
{
    public sealed partial class RangeZones : UserControl
    {
        public RangeZones()
        {
            InitializeComponent();
            Tag = AppResources.RangeZonesTag;
            CreatePingChart(flexChart);
        }

        void CreatePingChart(FlexChart chart)
        {
            chart.BeginUpdate();

            chart.Header = "Ping";

            var zone1 = new RangeZone(Color.FromRgb(0xe7, 0xf6, 0xec), name: "Good", maxY: 100);
            chart.Series.Add(zone1);

            var zone2 = new RangeZone(Color.FromRgb(0xff, 0xf6, 0xe2), name: "Fair", minY: 100, maxY: 200);
            chart.Series.Add(zone2);

            var zone3 = new RangeZone(Color.FromRgb(0xfd, 0xea, 0xea), name: "Poor", minY: 200);
            chart.Series.Add(zone3);

            foreach (var zone in new RangeZone[] { zone1, zone2, zone3 })
                zone.DataLabel.Position = LabelPosition.Right;

            var start = DateTime.Now.AddHours(-1);
            var duration = TimeSpan.FromHours(6);
            var interval = TimeSpan.FromSeconds(60);

            var data1 = DataService.GeneratePingData(new Profile
            {
                BaseLatencyMs = 18,
                JitterMs = 5,
                SpikeChance = 0.02,
                PacketLossChance = 0.002
            }, start: start, duration: duration, interval: interval);

            var data2 = DataService.GeneratePingData(new Profile
            {
                BaseLatencyMs = 85,
                JitterMs = 18,
                SpikeChance = 0.05,
                PacketLossChance = 0.01
            }, start: start, duration: duration, interval: interval);

            chart.Binding = "LatencyMs";
            chart.BindingX = "Timestamp";

            chart.ChartType = ChartType.Line;

            var series1 = new Series() { ItemsSource = data1, SeriesName = "8.8.8.8 (Google)", 
                Style = new ChartStyle() { Stroke = Qualitative.Dark2[0] } };

            var series2 = new Series() { ItemsSource = data2, SeriesName = "1.1.1.1 (Cloudflare)",
                Style = new ChartStyle() { Stroke = Qualitative.Dark2[2] } };

            chart.Series.Add(series1);
            chart.Series.Add(series2);

            chart.AxisX.Title = "Time →";
            chart.AxisY.Title = "Ping, ms →";

            chart.AxisX.MajorGrid = chart.AxisY.MajorGrid = true;
            chart.AxesOnTop = true;

            chart.LegendPosition = Position.Top;

            chart.EndUpdate();
        }


        public class PingSample
        {
            public DateTime Timestamp { get; set; }
            public double? LatencyMs { get; set; } // null = timeout / packet loss
        }

        public class Profile
        {
            public double BaseLatencyMs { get; set; }
            public double JitterMs { get; set; }
            public double SpikeChance { get; set; }
            public double PacketLossChance { get; set; }
        }

        public class DataService
        {
            public static List<PingSample> GeneratePingData(Profile profile, DateTime start, TimeSpan duration, TimeSpan interval)
            {
                var random = new Random(123);
                var result = new List<PingSample>();

                for (var time = start; time <= start + duration; time += interval)
                {
                    double? latency = GenerateLatency(random, profile, time, start);
                    result.Add(new PingSample { Timestamp = time, LatencyMs = latency });
                }

                return result;
            }

            private static double? GenerateLatency(Random random, Profile profile, DateTime timestamp, DateTime start)
            {
                if (random.NextDouble() < profile.PacketLossChance)
                    return null;

                var minutes = (timestamp - start).TotalMinutes;
                var latency = profile.BaseLatencyMs + RandomNormal(random, 0, profile.JitterMs);

                latency += Math.Sin(minutes / 30.0) * profile.JitterMs * 0.5;

                if (random.NextDouble() < profile.SpikeChance)
                    latency += random.Next(80, 400);

                return Math.Max(1, Math.Round(latency, 1));
            }

            private static double RandomNormal(Random random, double mean, double stdDev)
            {
                var u1 = 1.0 - random.NextDouble();
                var u2 = 1.0 - random.NextDouble();

                var randStdNormal =
                    Math.Sqrt(-2.0 * Math.Log(u1)) *
                    Math.Sin(2.0 * Math.PI * u2);

                return mean + stdDev * randStdNormal;
            }
        }
    }
}
