using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokeMatch.WPF.Models
{
    public class SettingsData
    {
        public double MusicVolume { get; set; } = 70;
        public double SoundEffectsVolume { get; set; } = 70;
        public double Brightness { get; set; } = 100;
        public bool IsFullscreen { get; set; } = false;
    }
}
