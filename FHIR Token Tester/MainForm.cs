using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace FHIR_Token_Tester;

public class MainForm : Form
{
    private readonly Label _lblBaseUrl = new() { Text = "Base URL", AutoSize = true };
    private readonly TextBox _txtBaseUrl = new() { Width = 760 };

    private readonly Label _lblPatientId = new() { Text = "Patient ID", AutoSize = true };
    private readonly TextBox _txtPatientId = new() { Width = 250 };

    private readonly Label _lblToken = new() { Text = "Token", AutoSize = true };
    private readonly TextBox _txtToken = new()
    {
        Width = 760,
        UseSystemPasswordChar = true
    };

    private readonly CheckBox _chkShowToken = new() { Text = "Show token", AutoSize = true };

    private readonly Label _lblRequestType = new() { Text = "Request Type", AutoSize = true };
    private readonly RadioButton _rbPatient = new()
    {
        Text = "Patient",
        AutoSize = true,
        Checked = true
    };
    private readonly RadioButton _rbObservation = new()
    {
        Text = "Observation",
        AutoSize = true
    };

    private readonly Label _lblObservationCodes = new() { Text = "Observation Codes", AutoSize = true };

    private readonly CheckedListBox _clbObservationCodes = new()
    {
        Width = 760,
        Height = 110,
        CheckOnClick = true
    };

    private readonly Button _btnCallApi = new() { Text = "Call API", Width = 120, Height = 32 };
    private readonly Button _btnClear = new() { Text = "Clear Output", Width = 120, Height = 32 };

    private readonly Label _lblStatus = new() { Text = "Ready", AutoSize = true };

    private readonly TextBox _txtOutput = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 10F)
    };

    private static readonly HttpClient HttpClient = CreateHttpClient();

    public MainForm()
    {
        Text = "FHIR API Caller";
        Width = 980;
        Height = 820;
        StartPosition = FormStartPosition.CenterScreen;

        _txtBaseUrl.Text = "https://fhir-ehr-code.cerner.com/r4/ec2458f2-1e24-41c8-b71b-0e701af7583d";
        _txtPatientId.Text = "12724066";

        LoadObservationCodes();

        _chkShowToken.CheckedChanged += (_, _) =>
        {
            _txtToken.UseSystemPasswordChar = !_chkShowToken.Checked;
        };

        _rbPatient.CheckedChanged += (_, _) => UpdateUiState();
        _rbObservation.CheckedChanged += (_, _) => UpdateUiState();

        _btnCallApi.Click += async (_, _) => await CallApiAsync();
        _btnClear.Click += (_, _) => _txtOutput.Clear();

        var topPanel = BuildTopPanel();

        Controls.Add(_txtOutput);
        Controls.Add(topPanel);

        UpdateUiState();
    }

    private Panel BuildTopPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 370,
            Padding = new Padding(12)
        };

        int labelX = 10;
        int inputX = 150;
        int y = 15;
        int rowGap = 38;

        _lblBaseUrl.Location = new Point(labelX, y + 4);
        _txtBaseUrl.Location = new Point(inputX, y);

        y += rowGap;
        _lblPatientId.Location = new Point(labelX, y + 4);
        _txtPatientId.Location = new Point(inputX, y);

        y += rowGap;
        _lblToken.Location = new Point(labelX, y + 4);
        _txtToken.Location = new Point(inputX, y);

        y += rowGap;
        _chkShowToken.Location = new Point(inputX, y);

        y += rowGap;
        _lblRequestType.Location = new Point(labelX, y + 4);
        _rbPatient.Location = new Point(inputX, y + 2);
        _rbObservation.Location = new Point(inputX + 100, y + 2);

        y += rowGap;
        _lblObservationCodes.Location = new Point(labelX, y + 4);
        _clbObservationCodes.Location = new Point(inputX, y);

        y += 130;
        _btnCallApi.Location = new Point(inputX, y);
        _btnClear.Location = new Point(inputX + 135, y);
        _lblStatus.Location = new Point(inputX + 280, y + 8);

        panel.Controls.Add(_lblBaseUrl);
        panel.Controls.Add(_txtBaseUrl);
        panel.Controls.Add(_lblPatientId);
        panel.Controls.Add(_txtPatientId);
        panel.Controls.Add(_lblToken);
        panel.Controls.Add(_txtToken);
        panel.Controls.Add(_chkShowToken);
        panel.Controls.Add(_lblRequestType);
        panel.Controls.Add(_rbPatient);
        panel.Controls.Add(_rbObservation);
        panel.Controls.Add(_lblObservationCodes);
        panel.Controls.Add(_clbObservationCodes);
        panel.Controls.Add(_btnCallApi);
        panel.Controls.Add(_btnClear);
        panel.Controls.Add(_lblStatus);

        return panel;
    }

    private void LoadObservationCodes()
    {
        var items = new List<LoincObservationItem>
        {
            new("8302-2", "Body height"),
            new("8462-4", "Diastolic blood pressure"),
            new("8480-6", "Systolic blood pressure"),
            new("2085-9", "HDL cholesterol"),
            new("2089-1", "LDL cholesterol"),
            new("55284-4", "Blood pressure systolic and diastolic")
        };

        _clbObservationCodes.Items.Clear();

        foreach (var item in items)
        {
            _clbObservationCodes.Items.Add(item, true);
        }
    }

    private void UpdateUiState()
    {
        bool isObservation = _rbObservation.Checked;
        _lblObservationCodes.Enabled = isObservation;
        _clbObservationCodes.Enabled = isObservation;
    }

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        };

        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(60)
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/146.0.0.0 Safari/537.36 Edg/146.0.0.0");

        return client;
    }

    private async Task CallApiAsync()
    {
        string baseUrl = _txtBaseUrl.Text.Trim().TrimEnd('/');
        string patientId = _txtPatientId.Text.Trim();
        string token = _txtToken.Text.Trim();

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            MessageBox.Show("Base URL is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(patientId))
        {
            MessageBox.Show("Patient ID is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            MessageBox.Show("Token is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_rbObservation.Checked && _clbObservationCodes.CheckedItems.Count == 0)
        {
            MessageBox.Show("Select at least one LOINC observation code.",
                "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string requestUrl = BuildRequestUrl(baseUrl, patientId);

        _btnCallApi.Enabled = false;
        _lblStatus.Text = "Calling API...";
        _txtOutput.Text = string.Empty;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using HttpResponseMessage response = await HttpClient.SendAsync(request);
            string rawResponse = await response.Content.ReadAsStringAsync();

            _txtOutput.Text = string.IsNullOrWhiteSpace(rawResponse)
                ? "<empty response>"
                : PrettyPrintJsonIfPossible(rawResponse);

            _lblStatus.Text = response.IsSuccessStatusCode
                ? $"Success ({(int)response.StatusCode})"
                : $"Failed ({(int)response.StatusCode})";
        }
        catch (TaskCanceledException)
        {
            _txtOutput.Text = "Request timed out.";
            _lblStatus.Text = "Timeout";
        }
        catch (Exception ex)
        {
            _txtOutput.Text = ex.ToString();
            _lblStatus.Text = "Error";
        }
        finally
        {
            _btnCallApi.Enabled = true;
        }
    }

    private string BuildRequestUrl(string baseUrl, string patientId)
    {
        if (_rbPatient.Checked)
        {
            return $"{baseUrl}/Patient/{Uri.EscapeDataString(patientId)}";
        }

        var selectedCodes = _clbObservationCodes.CheckedItems
            .Cast<LoincObservationItem>()
            .Select(x => $"http://loinc.org|{x.Code}");

        string codeParam = string.Join(",", selectedCodes);

        return $"{baseUrl}/Observation?code={Uri.EscapeDataString(codeParam)}&patient={Uri.EscapeDataString(patientId)}";
    }

    private static string PrettyPrintJsonIfPossible(string text)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(text);
            return JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }
        catch
        {
            return text;
        }
    }

    private sealed class LoincObservationItem
    {
        public string Code { get; }
        public string DisplayName { get; }

        public LoincObservationItem(string code, string displayName)
        {
            Code = code;
            DisplayName = displayName;
        }

        public override string ToString()
        {
            return $"{Code} - {DisplayName}";
        }
    }
}