using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SpeedTestApp
{
    public partial class Form1 : Form
    {
        private static readonly HttpClient client = new HttpClient();

        private Dictionary<string, string> servers = new Dictionary<string, string>()
        {
            { "100MB", "https://nbg1-speed.hetzner.com/100MB.bin" },
            { "1GB", "https://nbg1-speed.hetzner.com/1GB.bin" },
            { "10GB", "https://nbg1-speed.hetzner.com/10GB.bin" },
            { "Německo (Hetzner)", "https://speed.hetzner.de/100MB.bin" },
            { "Francie (OVH)", "https://proof.ovh.net/files/100Mb.dat" },
            { "Polsko (WAW)", "https://speedtest.waw.pl/100MB.bin" }
        };

        public Form1()
        {
            InitializeComponent();

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            cmbServer.DataSource = new BindingSource(servers, null);
            cmbServer.DisplayMember = "Key";
            cmbServer.ValueMember = "Value";

            numTests.Value = 3;

            ServicePointManager.ServerCertificateValidationCallback +=
        (sender, cert, chain, sslPolicyErrors) => true;
        }

        private async void btnTest_Click(object sender, EventArgs e)
        {
            btnTest.Enabled = false;
            lblResult.Text = "Testuji...";
            progressBar1.Value = 0;

            string url = ((KeyValuePair<string, string>)cmbServer.SelectedItem).Value;
            int testCount = (int)numTests.Value;

            double totalSpeed = 0;

            for (int i = 1; i <= testCount; i++)
            {
                lblResult.Text = $"Test {i}/{testCount}...";
                double speed = await RunDownloadTestWithGraph(url);
                totalSpeed += speed;
            }

            double average = totalSpeed / testCount;

            lblResult.Text = $"Průměrná rychlost: {average:F2} Mb/s";
            btnTest.Enabled = true;
        }

        private async Task<double> RunDownloadTestWithGraph(string url)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent", "Mozilla/5.0");

            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var contentLength = response.Content.Headers.ContentLength ?? -1L;
            var stream = await response.Content.ReadAsStreamAsync();

            byte[] buffer = new byte[8192];
            long totalRead = 0;
            int read;

            Stopwatch sw = new Stopwatch();
            sw.Start();

            // připravíme graf
            chartSpeed.Series.Clear();
            var series = chartSpeed.Series.Add("Rychlost (Mb/s)");
            series.ChartType = System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Line;

            double lastTime = 0;
            long lastRead = 0;

            while ((read = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                totalRead += read;

                double elapsed = sw.Elapsed.TotalSeconds;

                // měření každých 0.1 s
                if (elapsed - lastTime >= 0.1)
                {
                    double bytesDelta = totalRead - lastRead;
                    double speedMbps = (bytesDelta * 8) / (elapsed - lastTime) / 1024 / 1024;
                    series.Points.AddY(speedMbps);

                    lastRead = totalRead;
                    lastTime = elapsed;

                    if (contentLength > 0)
                    {
                        int percent = (int)((totalRead * 100) / contentLength);
                        progressBar1.Value = Math.Min(percent, 100);
                    }

                    Application.DoEvents(); // refresh UI během stahování
                }
            }

            sw.Stop();

            double seconds = sw.Elapsed.TotalSeconds;
            double averageSpeed = (totalRead * 8) / seconds / 1024 / 1024;

            return averageSpeed;
        }
    }
}