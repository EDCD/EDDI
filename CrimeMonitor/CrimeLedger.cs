using Res = EddiCrimeMonitor.Properties.CrimeLedger_Untranslated;
using System.Globalization;
using EddiDataDefinitions;
using EddiEvents;
using System;
using System.Collections.Generic;
using System.Linq;

namespace EddiCrimeMonitor
{
    internal static class CrimeLedgerHistorySource
    {
        internal const string ManualCorrection = "Manual correction";
        internal const string AuthorityReview = "Authority review";
    }

    /// <summary>Tracks typed event observations and manual corrections. Does not read or parse Journal records.</summary>
    internal sealed class CrimeLedger
    {
        internal CrimeLedgerState State { get; private set; }
        internal long Revision { get; private set; }
        private string system, station, body;
        private int? shipid;

        internal CrimeLedger(CrimeLedgerState state)
        {
            State = state ?? new CrimeLedgerState();
            if (State.version == 1)
            {
                foreach (var record in State.records)
                {
                    RestoreUnmatchedConfirmation(record, PendingCrimeAmount.Fine, record.unconfirmedfine);
                    RestoreUnmatchedConfirmation(record, PendingCrimeAmount.Bounty, record.unconfirmedbounty);
                }
                State.version = CrimeLedgerState.CurrentVersion;
            }
            else if (State.version != CrimeLedgerState.CurrentVersion)
            {
                throw new NotSupportedException(string.Format(CultureInfo.CurrentCulture, Res.UnsupportedLedgerVersion, State.version));
            }
            if (State.historyincomplete && string.IsNullOrEmpty(State.reconciliationreason)) { State.reconciliationreason = Res.NoOpeningBalance; }
            RemoveResolvedRecords();
        }

        private static void RestoreUnmatchedConfirmation(CrimeRecord record, PendingCrimeAmount component, long savedPending)
        {
            if (savedPending <= 0) { return; }

            // Version 1 saved the observations in delivery order, but recorded mismatches only as localized text.
            decimal pending = 0;
            CrimeLedgerHistory unmatched = null;
            var isBounty = component == PendingCrimeAmount.Bounty;
            foreach (var entry in record.history)
            {
                var amount = isBounty ? entry.bounty : entry.fine;
                switch (entry.source)
                {
                    case CrimeReportedEvent.NAME when entry.confirmed == false:
                        pending += amount ?? 0;
                        break;
                    case CrimeConfirmedEvent.NAME when amount > 0 && pending > 0:
                        if (pending == amount.Value)
                        {
                            pending = 0;
                            unmatched = null;
                        }
                        else
                        {
                            unmatched = entry;
                        }
                        break;
                    case EnteredSupercruiseEvent.NAME or JumpedEvent.NAME:
                        pending = 0;
                        unmatched = null;
                        break;
                    case CrimeLedgerHistorySource.ManualCorrection:
                        pending = (isBounty ? entry.correctedunconfirmedbounty : entry.correctedunconfirmedfine) ?? 0;
                        unmatched = null;
                        break;
                }
            }

            if (unmatched != null && pending == savedPending)
            {
                unmatched.unmatchedconfirmations |= component;
            }
        }

        internal static bool AccountsFor(Event e) => e is CrimeReportedEvent or CrimeConfirmedEvent or CrimePayoffEvent
            or EnteredSupercruiseEvent or JumpedEvent or DiedEvent or RespawnedEvent or MissionFailedEvent or MissionAbandonedEvent;

        internal static bool Handles(Event e) => AccountsFor(e) || e is LocationEvent or DockedEvent or UndockedEvent or ShipLoadoutEvent or NearSurfaceEvent;

        internal void Migrate(IEnumerable<FactionRecord> oldRecords)
        {
            if (State.migrated) { return; }
            foreach (var original in oldRecords)
            {
                if (original.fines == 0 && original.bounties == 0) { continue; }
                var copy = Newtonsoft.Json.JsonConvert.DeserializeObject<FactionRecord>(Newtonsoft.Json.JsonConvert.SerializeObject(original));
                State.migrationoriginals.Add(copy);
                var isAggregate = Superpower.FromNameOrEdName(original.faction) != null || original.interstellarBountyFactions?.Count > 0;
                (isAggregate ? State.archivedaggregates : State.importedbalances).Add(copy);
            }
            State.migrated = true;
        }

        internal bool Apply(Event e)
        {
            if (!Handles(e)) { return false; }
            ObserveContext(e);
            // Delivery eligibility belongs to the monitor's normal saved-timestamp guard.
            if (!AccountsFor(e)) { return true; }
            var financial = e is CrimeReportedEvent or CrimeConfirmedEvent or CrimePayoffEvent;
            var before = financial ? Newtonsoft.Json.JsonConvert.SerializeObject(State) : null;
            try
            {
                switch (e)
                {
                    case CrimeReportedEvent reported:
                        ApplyJurisdictions(reported, reported.jurisdictions);
                        break;
                    case CrimeConfirmedEvent confirmed:
                        ApplyJurisdictions(confirmed, confirmed.jurisdictions);
                        break;
                    case CrimePayoffEvent payoff:
                        ApplyJurisdictions(payoff, payoff.jurisdictions);
                        break;
                    case EnteredSupercruiseEvent or JumpedEvent:
                        ClearPendingAfterEscape(e);
                        break;
                    case DiedEvent or RespawnedEvent:
                        ReviewRedeployment(e);
                        return false;
                    case MissionFailedEvent failed when failed.fine > 0:
                        RecordMissionPenalty(failed, failed.missionid, failed.fine);
                        break;
                    case MissionAbandonedEvent abandoned when abandoned.fine > 0:
                        RecordMissionPenalty(abandoned, abandoned.missionid, abandoned.fine);
                        break;
                }
                RemoveResolvedRecords();
                Revision++;
                return true;
            }
            catch (OverflowException ex)
            {
                if (before != null) { State = Newtonsoft.Json.JsonConvert.DeserializeObject<CrimeLedgerState>(before); }
                Utilities.Logging.Warn("Crime accounting amounts could not be reconciled.", ex);
                MarkGap(Res.InvalidJournalAccounting);
                return false;
            }
        }

        private void ApplyJurisdictions(Event e, IEnumerable<CrimeJurisdiction> jurisdictions)
        {
            // Match by the original report, even when distinct reports share a timestamp.
            var sharedOffence = e is CrimeReportedEvent report &&
                report.jurisdictions.Any(j => j.type == CrimeJurisdictionType.Faction && !j.confirmed) &&
                report.jurisdictions.Any(j => j.type == CrimeJurisdictionType.Power && !j.confirmed)
                ? Guid.NewGuid() : (Guid?)null;
            foreach (var entry in jurisdictions)
            {
                var record = Find(entry.type, entry.name, entry.factionid, entry.powerid, entry.localizedname);
                var fine = entry switch
                {
                    CrimeReportedJurisdiction reported => reported.fine,
                    CrimeConfirmedJurisdiction confirmed => confirmed.confirmedfine,
                    CrimePayoffJurisdiction payoff => payoff.fine,
                    _ => null
                };
                var bounty = entry switch
                {
                    CrimeReportedJurisdiction reported => reported.bounty,
                    CrimeConfirmedJurisdiction confirmed => confirmed.confirmedbounty,
                    CrimePayoffJurisdiction payoff => payoff.bounty,
                    _ => null
                };
                var crime = e as CrimeReportedEvent;
                var payment = e as CrimePayoffEvent;
                var history = new CrimeLedgerHistory
                {
                    timestamp = e.timestamp, source = e.type, fine = fine, bounty = bounty,
                    crimetype = crime?.crimetype, victim = crime?.victim,
                    wasglobalpayoff = payment?.wasglobalpayoff, maxtierpaidoff = payment?.maxtierpaidoff,
                    system = system, station = station, body = body, shipid = shipid,
                    crimetier = (entry as CrimePayoffJurisdiction)?.crimetier,
                    confirmed = (entry as CrimeReportedJurisdiction)?.confirmed,
                    hostile = (entry as CrimeReportedJurisdiction)?.hostile
                };
                if (record == null)
                {
                    history.note = string.Format(CultureInfo.CurrentCulture, Res.AmbiguousObservationNote,
                        Newtonsoft.Json.JsonConvert.SerializeObject(entry));
                    State.unverifiedevidence.Add(history);
                    MarkGap(Res.AmbiguousObservation);
                    continue;
                }
                if (fine < 0 || bounty < 0) { Flag(record, Res.NegativeLiability); }
                else if (entry is CrimeReportedJurisdiction reported)
                {
                    record.hostile = reported.hostile;
                    record.hostilityupdated = e.timestamp;
                    record.hostilitysource = e.type;
                    if (reported.confirmed)
                    {
                        if (record.unconfirmedfine != 0 || record.unconfirmedbounty != 0)
                        {
                            Flag(record, Res.PendingConfirmationNeedsReview);
                            history.note = record.reconciliationreason;
                        }
                        record.confirmedfine = checked(record.confirmedfine + (fine ?? 0));
                        record.confirmedbounty = checked(record.confirmedbounty + (bounty ?? 0));
                    }
                    else
                    {
                        record.unconfirmedfine = checked(record.unconfirmedfine + (fine ?? 0));
                        record.unconfirmedbounty = checked(record.unconfirmedbounty + (bounty ?? 0));
                        history.sharedoffence = sharedOffence;
                        if (sharedOffence.HasValue)
                        {
                            if (fine > 0) { history.pendingamounts |= PendingCrimeAmount.Fine; }
                            if (bounty > 0) { history.pendingamounts |= PendingCrimeAmount.Bounty; }
                        }
                    }
                }
                else if (entry is CrimeConfirmedJurisdiction)
                {
                    Confirm(record, history, PendingCrimeAmount.Fine, fine);
                    Confirm(record, history, PendingCrimeAmount.Bounty, bounty);
                }
                else if (entry is CrimePayoffJurisdiction payoff)
                {
                    Pay(record, history, PendingCrimeAmount.Fine, fine);
                    Pay(record, history, PendingCrimeAmount.Bounty, bounty);
                    if (payoff.crimetier != null)
                    {
                        record.lastreportedtier = payoff.crimetier;
                        record.tierupdated = e.timestamp;
                        record.tiersource = e.type;
                    }
                }
                record.history.Add(history);
            }
        }

        private void RecordMissionPenalty(Event e, ulong missionid, long fine)
        {
            MarkGap(Res.MissionPenaltyNeedsReview);
            // Evidence only: not a second confirmed liability alongside Crime reported.
            State.unverifiedevidence.Add(new CrimeLedgerHistory
            {
                timestamp = e.timestamp, source = e.type, fine = fine,
                note = string.Format(CultureInfo.CurrentCulture, Res.MissionPenaltyNote, missionid),
                system = system, station = station, body = body, shipid = shipid
            });
        }

        internal void ObserveContext(Event e)
        {
            switch (e)
            {
                case LocationEvent location:
                    system = location.systemname ?? system; station = location.station; body = location.bodyname;
                    break;
                case DockedEvent docked:
                    system = docked.system ?? system; station = docked.station; body = null;
                    break;
                case JumpedEvent jumped:
                    system = jumped.system ?? system; station = null; body = jumped.star;
                    break;
                case UndockedEvent:
                    station = null;
                    break;
                case EnteredSupercruiseEvent:
                    station = body = null;
                    break;
                case NearSurfaceEvent surface:
                    system = surface.systemname ?? system;
                    body = surface.approaching_surface ? surface.bodyname : null;
                    break;
                case ShipLoadoutEvent loadout:
                    shipid = loadout.shipid;
                    break;
            }
        }

        internal bool IsAmbiguous(CrimeRecord record) => record.factionid == null && record.powerid == null &&
            State.records.Any(r => r != record && string.Equals(r.type, record.type, StringComparison.OrdinalIgnoreCase) && Normalize(r.name) == Normalize(record.name));

        internal void MoveAmbiguousToEvidence(CrimeRecord record)
        {
            if (!State.records.Contains(record) || !IsAmbiguous(record)) { throw new InvalidOperationException(Res.SelectAmbiguousAuthority); }
            State.unverifiedevidence.AddRange(record.history);
            State.unverifiedevidence.Add(new CrimeLedgerHistory { timestamp = DateTime.UtcNow, source = CrimeLedgerHistorySource.AuthorityReview,
                fine = record.confirmedfine, bounty = record.confirmedbounty,
                note = string.Format(CultureInfo.CurrentCulture, Res.AmbiguousRowNote, record.type, record.name, record.unconfirmedfine, record.unconfirmedbounty) });
            State.records.Remove(record);
            MarkGap(Res.AmbiguousRowExcluded);
            Revision++;
        }

        private void RemoveResolvedRecords()
        {
            State.records.RemoveAll(r => !r.needsreconciliation && r.confirmedfine == 0 && r.confirmedbounty == 0 &&
                r.unconfirmedfine == 0 && r.unconfirmedbounty == 0);
        }

        internal void RequestReview(CrimeRecord record)
        {
            if (!State.records.Contains(record)) { throw new InvalidOperationException(Res.UnknownAuthority); }
            Flag(record, Res.ManualReviewNote);
            record.history.Add(new CrimeLedgerHistory { timestamp = DateTime.UtcNow,
                source = CrimeLedgerHistorySource.AuthorityReview, note = Res.ManualReviewNote });
            Revision++;
        }

        internal void MarkReviewed()
        {
            State.historyincomplete = false;
            State.reconciliationreason = null;
            Revision++;
        }
        private static string Normalize(string name) => name?.Trim().ToUpperInvariant();
        private static void Flag(CrimeRecord record, string reason) { record.needsreconciliation = true; record.reconciliationreason = reason; }
        internal void MarkGap(string reason)
        {
            if (!State.historyincomplete || State.reconciliationreason != reason) { Revision++; }
            State.historyincomplete = true;
            State.reconciliationreason = reason;
        }
        internal CrimeRecord Find(string type, string name, ulong? faction = null, long? power = null, string localizedname = null)
        {
            type ??= CrimeJurisdictionType.Unknown;
            var sameType = State.records.Where(r => string.Equals(r.type, type, StringComparison.OrdinalIgnoreCase)).ToList();
            var exact = sameType.FirstOrDefault(r => (faction != null && r.factionid == faction) || (power != null && r.powerid == power));
            var names = sameType.Where(r => Normalize(r.name) == Normalize(name)).ToList();
            if (faction == null && power == null && names.Count > 1) { return null; }
            if (exact == null && names.Count == 1)
            {
                var candidate = names[0];
                if ((faction == null || candidate.factionid == null || candidate.factionid == faction) &&
                    (power == null || candidate.powerid == null || candidate.powerid == power)) { exact = candidate; }
            }
            if (exact == null)
            {
                exact = new CrimeRecord { type = type, name = name, factionid = faction, powerid = power };
                State.records.Add(exact);
                if (names.Count > 0) { Flag(exact, Res.AmbiguousIdentity); }
            }
            exact.factionid ??= faction;
            exact.powerid ??= power;
            exact.name = name ?? exact.name;
            exact.localizedname = localizedname ?? exact.localizedname;
            Revision++;
            return exact;
        }

        private void Confirm(CrimeRecord record, CrimeLedgerHistory observation, PendingCrimeAmount component, long? amount)
        {
            if (amount is null or 0) { return; }
            var isBounty = component == PendingCrimeAmount.Bounty;
            var pending = isBounty ? record.unconfirmedbounty : record.unconfirmedfine;
            if (amount != pending)
            {
                AddReviewDetail(observation, Res.UnmatchedConfirmationDetail, component, amount.Value, pending);
                Flag(record, observation.note);
                if (record.type == CrimeJurisdictionType.Power)
                {
                    // An explicit mismatch supersedes an inferred omission for this component.
                    ClearPendingLinks(record, component);
                }
                if (pending > 0) { observation.unmatchedconfirmations |= component; }
                return;
            }

            if (record.type == CrimeJurisdictionType.Faction)
            {
                var matchedOffences = record.history
                    .Where(h => (h.pendingamounts & component) != 0 && h.sharedoffence.HasValue)
                    .Select(h => h.sharedoffence).ToHashSet();
                if (matchedOffences.Count > 0)
                {
                    foreach (var power in State.records.Where(r => r.type == CrimeJurisdictionType.Power))
                    {
                        foreach (var offence in power.history.Where(h => matchedOffences.Contains(h.sharedoffence)))
                        {
                            offence.possibleconfirmations |= offence.pendingamounts & component;
                        }
                    }
                }
            }

            if (isBounty)
            {
                record.confirmedbounty = checked(record.confirmedbounty + pending);
                record.unconfirmedbounty = 0;
            }
            else
            {
                record.confirmedfine = checked(record.confirmedfine + pending);
                record.unconfirmedfine = 0;
            }
            ClearPendingLinks(record, component);
        }

        private static void ClearPendingLinks(CrimeRecord record, PendingCrimeAmount amounts)
        {
            foreach (var offence in record.history)
            {
                offence.pendingamounts &= ~amounts;
                offence.possibleconfirmations &= ~amounts;
                offence.unmatchedconfirmations &= ~amounts;
            }
        }

        private void ClearPendingAfterEscape(Event e)
        {
            foreach (var record in State.records.Where(r => r.unconfirmedfine != 0 || r.unconfirmedbounty != 0))
            {
                // Separate CrimeConfirm records can follow one another. Wait for a transition
                // before treating an unreported Power amount as a reconciliation issue.
                var uncertainFine = PossibleConfirmation(record, PendingCrimeAmount.Fine);
                var uncertainBounty = PossibleConfirmation(record, PendingCrimeAmount.Bounty);
                if (uncertainFine > 0 || uncertainBounty > 0)
                {
                    var reason = string.Format(CultureInfo.CurrentCulture, Res.OmittedPowerConfirmation,
                        record.DisplayName, uncertainFine, uncertainBounty);
                    Flag(record, reason);
                    record.history.Add(new CrimeLedgerHistory { timestamp = e.timestamp, source = e.type,
                        fine = uncertainFine, bounty = uncertainBounty, note = reason });
                }

                // An observed confirmation mismatch leaves the affected component unresolved.
                var unmatched = record.history.Aggregate(PendingCrimeAmount.None, (amounts, entry) => amounts | entry.unmatchedconfirmations);
                var clearedFine = (unmatched & PendingCrimeAmount.Fine) != 0 ? 0 : record.unconfirmedfine - uncertainFine;
                var clearedBounty = (unmatched & PendingCrimeAmount.Bounty) != 0 ? 0 : record.unconfirmedbounty - uncertainBounty;
                if (clearedFine > 0 || clearedBounty > 0)
                {
                    record.history.Add(new CrimeLedgerHistory { timestamp = e.timestamp, source = e.type,
                        fine = clearedFine, bounty = clearedBounty, note = Res.EscapeNote });
                }
                record.unconfirmedfine = record.unconfirmedbounty = 0;
                ClearPendingLinks(record, PendingCrimeAmount.Fine | PendingCrimeAmount.Bounty);
            }
        }

        private static long PossibleConfirmation(CrimeRecord record, PendingCrimeAmount component) =>
            record.history.Where(h => (h.possibleconfirmations & component) != 0)
                .Sum(h => (component == PendingCrimeAmount.Bounty ? h.bounty : h.fine) ?? 0);

        private static void AddReviewDetail(CrimeLedgerHistory observation, string format, PendingCrimeAmount component, long reported, long tracked)
        {
            var label = component == PendingCrimeAmount.Bounty ? Res.Bounty : Res.Fine;
            var detail = string.Format(CultureInfo.CurrentCulture, format, label, reported, tracked);
            observation.note = observation.note == null ? detail : observation.note + " " + detail;
        }

        private static void Pay(CrimeRecord record, CrimeLedgerHistory observation, PendingCrimeAmount component, long? amount)
        {
            if (amount is null or 0) { return; }
            var isBounty = component == PendingCrimeAmount.Bounty;
            var tracked = isBounty ? record.confirmedbounty : record.confirmedfine;
            if (amount > tracked)
            {
                AddReviewDetail(observation, Res.UnmatchedPayoffDetail, component, amount.Value, tracked);
                Flag(record, observation.note);
            }

            if (isBounty) { record.confirmedbounty -= Math.Min(tracked, amount.Value); }
            else { record.confirmedfine -= Math.Min(tracked, amount.Value); }
        }

        private void ReviewRedeployment(Event e)
        {
            var respawn = e as RespawnedEvent;
            var hasTrackedDebt = State.records.Any(r => r.confirmedfine != 0 || r.confirmedbounty != 0 ||
                r.unconfirmedfine != 0 || r.unconfirmedbounty != 0 || r.needsreconciliation);
            if (hasTrackedDebt || respawn?.price > 0)
            {
                var reason = respawn == null ? Res.DeathNeedsReview :
                    string.Format(CultureInfo.CurrentCulture, Res.RespawnNeedsReview, respawn.trigger ?? Res.Unknown, respawn.price);
                MarkGap(reason);
                Utilities.Logging.Warn($"Crime balance review needed after {e.type} ({respawn?.trigger ?? "no option"}).");
            }
            // An outcome can invalidate an open edit even when there is no tracked debt to flag.
            Revision++;
        }

        internal void ValidateCorrection(CrimeRecord record, long fine, long bounty, long pendingFine, long pendingBounty)
        {
            if (new[] { fine, bounty, pendingFine, pendingBounty }.Any(a => a < 0)) { throw new ArgumentOutOfRangeException(nameof(fine), Res.InvalidAmount); }
            if (IsAmbiguous(record))
            { throw new InvalidOperationException(Res.CorrectAmbiguousAuthority); }
        }

        internal void Correct(CrimeRecord record, long fine, long bounty, long pendingFine, long pendingBounty)
        {
            ValidateCorrection(record, fine, bounty, pendingFine, pendingBounty);
            record.history.Add(new CrimeLedgerHistory { timestamp = DateTime.UtcNow, source = CrimeLedgerHistorySource.ManualCorrection,
                fine = fine, bounty = bounty,
                correctedunconfirmedfine = pendingFine, correctedunconfirmedbounty = pendingBounty,
                note = string.Format(CultureInfo.CurrentCulture, Res.CorrectionNote, record.confirmedfine, record.confirmedbounty, record.unconfirmedfine, record.unconfirmedbounty) });
            ClearPendingLinks(record, PendingCrimeAmount.Fine | PendingCrimeAmount.Bounty);
            record.confirmedfine = fine; record.confirmedbounty = bounty;
            record.unconfirmedfine = pendingFine; record.unconfirmedbounty = pendingBounty;
            record.needsreconciliation = false; record.reconciliationreason = null;
            RemoveResolvedRecords();
            Revision++;
        }
    }
}
