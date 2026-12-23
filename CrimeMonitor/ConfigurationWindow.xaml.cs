using EddiCore;
using EddiDataDefinitions;
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace EddiCrimeMonitor
{
    /// <summary>
    /// Interaction logic for UserControl1.xaml
    /// </summary>
    public partial class ConfigurationWindow
    {
        private static CrimeMonitor crimeMonitor()
        {
            return (CrimeMonitor)EDDI.Instance.ObtainMonitor("Crime monitor");
        }

        public ConfigurationWindow()
        {
            InitializeComponent();

            var monitor = crimeMonitor();
            if ( monitor != null )
            {
                var view = new CollectionViewSource
                {
                    Source = monitor.criminalrecord,
                    IsLiveFilteringRequested = true
                };
                view.LiveFilteringProperties.Add(nameof(FactionRecord.claims));
                view.Filter += (_, args) =>
                {
                    args.Accepted = args.Item is FactionRecord record &&
                        (record.claims != 0 || !record.HasSavedLiabilities);
                };
                criminalRecord.ItemsSource = view.View;
            }
            Loaded += ConfigurationWindow_Loaded;
            Unloaded += ConfigurationWindow_Unloaded;
        }

        private void ConfigurationWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var monitor = crimeMonitor();
            if ( monitor != null )
            {
                monitor.RecordUpdatedEvent += crimeMonitorUpdated;
            }
            updateModifiersEstimateSummary();
        }

        private void ConfigurationWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            var monitor = crimeMonitor();
            if ( monitor != null )
            {
                monitor.RecordUpdatedEvent -= crimeMonitorUpdated;
            }
        }

        private void crimeMonitorUpdated(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(updateModifiersEstimateSummary));
        }

        private void updateModifiersEstimateSummary()
        {
            var monitor = crimeMonitor();
            if ( monitor == null )
            {
                modifiersEstimateSummary.Visibility = Visibility.Collapsed;
                liabilityModifierText.Visibility = Visibility.Collapsed;
                return;
            }

            var reviewTrigger = monitor.ClaimsReviewTrigger;
            claimsReview.Visibility = reviewTrigger == null ? Visibility.Collapsed : Visibility.Visible;
            claimsReviewMessage.Text = reviewTrigger == null ? string.Empty : string.Format(
                CultureInfo.CurrentCulture, Properties.CrimeMonitor.claims_review_after_redeploy, reviewTrigger );

            var power = EDDI.Instance.GameState.CurrentStarSystem?.Power?.localizedName ?? string.Empty;
            var rank = monitor.PledgedPowerRank;
            var bountyVoucherBonus = monitor.PowerplayBountyBonus;
            long finalBountyClaims;
            lock ( CrimeMonitor.recordLock )
            {
                finalBountyClaims = monitor.criminalrecord.Sum( record => record.bountyclaims );
            }

            if ( bountyVoucherBonus is decimal bonus && finalBountyClaims > 0 )
            {
                modifiersEstimateText.Text = string.Format(
                    CultureInfo.CurrentCulture, Properties.CrimeMonitor.powerplay_bounty_boost_active,
                    power, rank, (int)decimal.Round( bonus * 100, 0 ), finalBountyClaims );
                modifiersEstimateSummary.Visibility = Visibility.Visible;
            }
            else
            {
                modifiersEstimateSummary.Visibility = Visibility.Collapsed;
            }

            if ( monitor.PowerplayCrimeReduction is decimal reduction )
            {
                liabilityModifierText.Text = string.Format(
                    CultureInfo.CurrentCulture, Properties.CrimeMonitor.powerplay_crime_reduction_context,
                    power, rank, reduction );
                liabilityModifierText.Visibility = Visibility.Visible;
            }
            else
            {
                liabilityModifierText.Visibility = Visibility.Collapsed;
            }
        }

        private void addRecord(object sender, RoutedEventArgs e)
        {
            var record = new FactionRecord(Properties.CrimeMonitor.blank_faction);
            lock (CrimeMonitor.recordLock)
            {
                crimeMonitor()?.criminalrecord.Add(record);
            }
            crimeMonitor()?.writeRecord();
        }

        private void removeRecord(object sender, RoutedEventArgs e)
        {
            var record = (FactionRecord)((Button)e.Source).DataContext;
            crimeMonitor()?.RemoveClaims(record);
        }

        private async void updateRecord(object sender, RoutedEventArgs e)
        {
            if ( sender is Button updateButton && updateButton.DataContext is FactionRecord record )
            {
                if ( !record.HasSavedLiabilities && record.faction != Properties.CrimeMonitor.blank_faction )
                {
                    updateButton.IsEnabled = false;

                    try
                    {
                        var Allegiance = Superpower.FromNameOrEdName( record.faction );
                        if ( Allegiance == null )
                        {
                            await crimeMonitor().GetFactionDataAsync( record, record.system );
                        }
                        else
                        {
                            record.Allegiance = Allegiance;
                        }
                        crimeMonitor()?.writeRecord();
                    }
                    catch ( OperationCanceledException )
                    {
                        // Task cancelled
                    }
                    finally
                    {
                        updateButton.IsEnabled = true;
                    }
                }
            }
        }

        private void criminalRecordBeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            // The authority and location on a mixed row also belong to its saved liabilities.
            e.Cancel = e.Column != claimsColumn && e.Row.Item is FactionRecord { HasSavedLiabilities: true };
        }

        private void criminalRecordEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit)
            {
                Dispatcher.BeginInvoke(new Action(() => crimeMonitor()?.writeRecord()));
            }
        }

        private void markClaimsReviewed(object sender, RoutedEventArgs e)
        {
            crimeMonitor()?.MarkClaimsReviewed();
        }
    }
}
