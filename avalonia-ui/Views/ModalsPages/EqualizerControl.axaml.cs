using Avalonia.Controls;
using MusicX.Services.Player.Sources;
using System;
using VK_UI3.DB;

namespace VK_UI3.Views.ModalsPages
{
    public partial class EqualizerControl : UserControl
    {
        public event EventHandler EqualizerChanged;

        public EqualizerControl()
        {
            InitializeComponent();
            LoadSettings();
        }

        public string GetEqualizerFilterString()
        {
            return $"equalizer=f=30:width_type=h:width=20:g={Slider30Hz.Value}," +
                   $"equalizer=f=60:width_type=h:width=40:g={Slider60Hz.Value}," +
                   $"equalizer=f=80:width_type=h:width=60:g={Slider80Hz.Value}," +
                   $"equalizer=f=120:width_type=h:width=80:g={Slider120Hz.Value}," +
                   $"equalizer=f=250:width_type=h:width=100:g={Slider250Hz.Value}," +
                   $"equalizer=f=400:width_type=h:width=150:g={Slider400Hz.Value}," +
                   $"equalizer=f=600:width_type=h:width=200:g={Slider600Hz.Value}," +
                   $"equalizer=f=1000:width_type=h:width=300:g={Slider1kHz.Value}," +
                   $"equalizer=f=2500:width_type=h:width=600:g={Slider2_5kHz.Value}," +
                   $"equalizer=f=4000:width_type=h:width=1000:g={Slider4kHz.Value}," +
                   $"equalizer=f=6000:width_type=h:width=1500:g={Slider6kHz.Value}," +
                   $"equalizer=f=8000:width_type=h:width=2000:g={Slider8kHz.Value}," +
                   $"equalizer=f=10000:width_type=h:width=3000:g={Slider10kHz.Value}," +
                   $"equalizer=f=12000:width_type=h:width=4000:g={Slider12kHz.Value}," +
                   $"equalizer=f=16000:width_type=h:width=5000:g={Slider16kHz.Value}";
        }

        public AudioEqualizer getEqualizes()
        {
            var eq = new AudioEqualizer();
            eq.SetBandGain("30Hz", (float)Slider30Hz.Value);
            eq.SetBandGain("60Hz", (float)Slider60Hz.Value);
            eq.SetBandGain("80Hz", (float)Slider80Hz.Value);
            eq.SetBandGain("120Hz", (float)Slider120Hz.Value);
            eq.SetBandGain("250Hz", (float)Slider250Hz.Value);
            eq.SetBandGain("400Hz", (float)Slider400Hz.Value);
            eq.SetBandGain("600Hz", (float)Slider600Hz.Value);
            eq.SetBandGain("1kHz", (float)Slider1kHz.Value);
            eq.SetBandGain("2.5kHz", (float)Slider2_5kHz.Value);
            eq.SetBandGain("4kHz", (float)Slider4kHz.Value);
            eq.SetBandGain("6kHz", (float)Slider6kHz.Value);
            eq.SetBandGain("8kHz", (float)Slider8kHz.Value);
            eq.SetBandGain("10kHz", (float)Slider10kHz.Value);
            eq.SetBandGain("12kHz", (float)Slider12kHz.Value);
            eq.SetBandGain("16kHz", (float)Slider16kHz.Value);
            return eq;
        }

        public void LoadSettings()
        {
            try
            {
                var enabled = SettingsTable.GetSetting("Equalizer_Enabled", "1");
                if (EnableSwitch != null)
                    EnableSwitch.IsChecked = enabled.settingValue == "1";
            }
            catch
            {
            }
        }
    }
}
