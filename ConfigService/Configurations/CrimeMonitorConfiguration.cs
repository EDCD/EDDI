using EddiDataDefinitions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace EddiConfigService.Configurations
{
    /// <summary>Storage for configuration of criminal record details</summary>
    [JsonObject(MemberSerialization.OptOut), RelativePath(@"\crimemonitor.json")]
    public class CrimeMonitorConfiguration : Config
    {
        private ObservableCollection<FactionRecord> _criminalrecord = [ ];
        private Dictionary<string, string> _homeSystems = [ ];
        private DateTime _updatedat;

        public ObservableCollection<FactionRecord> criminalrecord
        {
            get => _criminalrecord;
            set
            {
                value ??= [];
                if ( Equals( value, _criminalrecord ) )
                {
                    return;
                }

                _criminalrecord = value;
                OnPropertyChanged();
            }
        }

        public Dictionary<string, string> homeSystems
        {
            get => _homeSystems;
            set
            {
                value ??= [];
                if ( Equals( value, _homeSystems ) )
                {
                    return;
                }

                _homeSystems = value;
                OnPropertyChanged();
            }
        }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string claimsReviewTrigger { get; set; }

        public DateTime updatedat
        {
            get => _updatedat;
            set
            {
                if ( value.Equals( _updatedat ) )
                {
                    return;
                }

                _updatedat = value;
                OnPropertyChanged();
            }
        }
    }
}
