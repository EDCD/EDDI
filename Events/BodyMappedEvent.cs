using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class BodyMappedEvent (
        DateTime timestamp,
        string bodyName,
        ulong systemAddress,
        int probesUsed,
        int efficiencyTarget )
        : Event( timestamp, NAME )
    {
        public const string NAME = "Body mapped";
        public const string DESCRIPTION = "Triggered after mapping a body with the Surface Area Analysis scanner";
        public const string SAMPLE = @"{ ""timestamp"":""2018-10-05T15:06:12Z"", ""event"":""SAAScanComplete"", ""BodyName"":""Eranin 5"", ""BodyID"":5, ""SystemAddress"":2832631632594, ""ProbesUsed"":6, ""EfficiencyTarget"":9 }";

        // Variable names for this event should match the class property names for maximum compatibility with the BodyDetails() function in Cottle

        [PublicAPI("The name of the body that has been mapped")]
        public string bodyname => body?.bodyname ?? bodyName;

        [PublicAPI( "The numeric ID of the body that has been mapped" )]
        public long? bodyId => body?.bodyId ?? JournalBodyId;

        [PublicAPI("The name of the system containing the mapped body")]
        public string systemname => body?.systemname;

        [PublicAPI( "The numeric system address of the system containing the mapped body" )]
        public ulong systemAddress { get; private set; } = systemAddress;

        [PublicAPI("The short name of the body, less the system name")]
        public string shortname => body?.shortname;

        [PublicAPI("The body type of the body that has been mapped (e.g. 'Planet', 'Moon', 'Star' etc.)")]
        public string bodytype => (body?.bodyType ?? BodyType.None).localizedName;

        [PublicAPI("The type of body that has been mapped (High metal content body etc)")]
        public string planettype => (body?.planetClass ?? PlanetClass.None).localizedName;  // This matches the object property reported from the BodyDetails() function

        [PublicAPI("The mass of the body that has been mapped, relative to Earth's mass")]
        public decimal? earthmass => body?.earthmass;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with mass at or below this body's mass, including equal values. Null if undefined." )]
        public decimal? massprobability => body?.massprobability;

        [PublicAPI("The radius of the body that has been mapped, in kilometres")]
        public decimal? radius => body?.radius;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with radius at or below this body's radius, including equal values. Null if undefined." )]
        public decimal? radiusprobability => body?.radiusprobability;

        [PublicAPI("The surface gravity of the body that has been mapped, relative to Earth's gravity")]
        public decimal? gravity => body?.gravity;

        [PublicAPI( "Estimated percentage (0–100) of planets of the same planet type with gravity at or below this body's gravity, including equal values. Undefined for stars or when the measurement or reference distribution is unavailable; zero is valid. Returned without deliberate rounding." )]
        public decimal? gravityprobability => body?.gravityprobability;

        [PublicAPI("The surface temperature of the body that has been mapped, in Kelvin (only available if DSS equipped)")]
        public decimal? temperature => body?.temperature;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with temperature at or below this body's temperature, including equal values. Null if undefined." )]
        public decimal? tempprobability => body?.tempprobability;

        [PublicAPI("The surface pressure of the body that has been mapped, in standard atmospheres (atm) (only available if DSS equipped)")]
        public decimal? pressure => body?.pressure;

        [PublicAPI( "Estimated percentage (0–100) of planets of the same planet type with atmospheric pressure at or below this body's pressure, including equal values. Undefined for stars or when the measurement or reference distribution is unavailable; zero is valid. Returned without deliberate rounding." )]
        public decimal? pressureprobability => body?.pressureprobability;

        [PublicAPI("True if the body is tidally locked (only available if DSS equipped)")]
        public bool? tidallylocked => body?.tidallylocked;

        [PublicAPI("True if the body is landable (only available if DSS equipped)")]
        public bool? landable => body?.landable;

        [PublicAPI("The atmosphere of the body that has been mapped (only available if DSS equipped)")]
        public string atmosphere => (body?.atmosphereclass ?? AtmosphereClass.None).localizedName; // This matches the object property reported from the BodyDetails() function

        [PublicAPI("The composition of the atmosphere of the body that has been mapped (array of objects) (only available if DSS equipped)")]
        public List<AtmosphereComposition> atmospherecompositions => body?.atmospherecompositions;

        [PublicAPI("The composition of the body's solids that has been mapped (array of objects) (only available if DSS equipped)")]
        public List<SolidComposition> solidcompositions => body?.solidcompositions;

        [PublicAPI("The volcanism of the body that has been mapped (only available if DSS equipped)")]
        public Volcanism volcanism => body?.volcanism;

        [PublicAPI("The distance in LS from the main star")]
        public decimal? distance => body?.distance;

        [PublicAPI("The orbital period in Earth days. Negative values describe retrograde motion.")]
        public decimal? orbitalperiod => body?.orbitalperiod;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with an orbital period at or below this body's reported orbital period in Earth days, including equal values. Negative periods describe retrograde motion; -10 is treated as lower than -2, not as a shorter cycle. Use orbitaldurationprobability to compare cycle lengths in either direction. Null if undefined." )]
        public decimal? orbitalperiodprobability => body?.orbitalperiodprobability;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with an orbital cycle this short or shorter in Earth days, ignoring direction and including equal cycle lengths in either direction. Periods of -10 days and 10 days both mean a ten-day cycle. Null if undefined." )]
        public decimal? orbitaldurationprobability => body?.orbitaldurationprobability;

        [PublicAPI("The rotational period in Earth days. Negative values describe retrograde rotation.")]
        public decimal? rotationalperiod => body?.rotationalperiod;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with a rotational period at or below this body's reported rotational period in Earth days, including equal values. Negative periods describe retrograde rotation; -10 is treated as lower than -2, not as a shorter cycle. Use rotationaldurationprobability to compare cycle lengths in either direction. Null if undefined." )]
        public decimal? rotationalperiodprobability => body?.rotationalperiodprobability;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with a rotational cycle this short or shorter in Earth days, ignoring direction and including equal cycle lengths in either direction. Periods of -10 days and 10 days both mean a ten-day cycle. Null if undefined." )]
        public decimal? rotationaldurationprobability => body?.rotationaldurationprobability;

        [PublicAPI("The semi major axis of the body's orbit, in light seconds")]
        public decimal? semimajoraxis => body?.semimajoraxis;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with semi-major axis at or below this body's semi-major axis in light seconds, including equal values. Null if undefined." )]
        public decimal? semimajoraxisprobability => body?.semimajoraxisprobability;

        [PublicAPI("The orbital eccentricity of the body")]
        public decimal? eccentricity => body?.eccentricity;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with orbital eccentricity at or below this body's eccentricity, including equal values. Null if undefined." )]
        public decimal? eccentricityprobability => body?.eccentricityprobability;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with orbital eccentricity at or above this body's eccentricity, including equal values. A smaller percentage means fewer comparable bodies are this eccentric or more eccentric. Null if undefined." )]
        public decimal? eccentricityupperprobability => body?.eccentricityupperprobability;

        [PublicAPI("The orbital inclination of the body, in degrees")]
        public decimal? inclination => body?.inclination;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with orbital inclination at or below this body's reported angle in degrees, including equal values. Negative angles are compared as reported: -10 degrees is lower than -2 degrees, even though it is farther from zero. Null if undefined." )]
        public decimal? inclinationprobability => body?.inclinationprobability;

        [PublicAPI("The argument of periapsis of the body, in degrees")]
        public decimal? periapsis => body?.periapsis;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with argument of periapsis at or below this body's value in degrees, including equal values. This is an ordinary numerical comparison, not an angular distance comparison. Null if undefined." )]
        public decimal? periapsisprobability => body?.periapsisprobability;

        [PublicAPI("A list of the body's rings (as ring objects)")]
        public List<Ring> rings => body?.rings;

        [PublicAPI("The level of reserves in the rings if applicable (Pristine/Major/Common/Low/Depleted)")]
        public string reserves => (body?.reserveLevel ?? ReserveLevel.None).localizedName; // This matches the object property reported from the BodyDetails() function

        [PublicAPI("A list of materials present on the body that has been mapped")]
        public List<MaterialPresence> materials => body?.materials;

        [PublicAPI("Whether the body can be, is in the process of, or has been terraformed (only available if DSS equipped)")]
        public string terraformstate => (body?.terraformState ?? TerraformState.NotTerraformable).localizedName; // This matches the object property reported from the BodyDetails() function

        [PublicAPI("Axial tilt for the body, in degrees (only available if DSS equipped)")]
        public decimal? tilt => body?.tilt;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with axial tilt at or below this body's reported angle in degrees, including equal values. Negative angles are compared as reported: -10 degrees is lower than -2 degrees, even though it is farther from zero. Null if undefined." )]
        public decimal? tiltprobability => body?.tiltprobability;

        [PublicAPI("The average density of the body, in kg per cubic meter")]
        public decimal? density => body?.density;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with density at or below this body's density, including equal values. Null if undefined." )]
        public decimal? densityprobability => body?.densityprobability;

        [PublicAPI("The estimated value of the current scan")]
        public long? estimatedvalue => body?.estimatedvalue;

        [PublicAPI("Whether this body's scan data has already been registered with Universal Cartographics")]
        public bool? alreadydiscovered => body?.alreadydiscovered;

        [PublicAPI("Whether this body's map data has already been registered with Universal Cartographics")]
        public bool? alreadymapped => body?.alreadymapped;

        [PublicAPI("The number of probes used to map the body")]
        public int probesused { get; private set; } = probesUsed;

        [PublicAPI("The efficiency target for the number of probes used to map the body")]
        public int efficiencytarget { get; private set; } = efficiencyTarget;

        // Not intended to be user facing

        public DateTime? scanned => body?.scannedDateTime;

        public DateTime? mapped => body?.mappedDateTime;

        [Obsolete("Use 'bodyname' instead")]
        public string name => body?.bodyname ?? bodyName;

        public string bodyName { get; private set; } = bodyName;

        public Body body { get; private set; }

        // Journal identity remains available when the body is not cached.
        public long? JournalBodyId { get; init; }

        public static bool Handle ( DateTime timestamp, string line, IDictionary<string, object> data, ref List<Event> events, bool fromLogLoad )
        {
            var bodyName = JsonParsing.getString(data, "BodyName");
            var bodyId = JsonParsing.getOptionalLong(data, "BodyID");
            var systemAddress = JsonParsing.getULong(data, "SystemAddress");
            var probesUsed = JsonParsing.getInt(data, "ProbesUsed");
            var efficiencyTarget = JsonParsing.getInt(data, "EfficiencyTarget");

            if ( bodyName.EndsWith( " Ring" ) )
            {
                // This event should actually be resolved as a RingMappedEvent.
                events.Add( new RingMappedEvent( timestamp, bodyName, null, systemAddress, probesUsed, efficiencyTarget ) { JournalBodyId = bodyId, raw = line, fromLoad = fromLogLoad } );
            }
            else
            {
                events.Add( new BodyMappedEvent( timestamp, bodyName, systemAddress, probesUsed, efficiencyTarget ) { JournalBodyId = bodyId, raw = line, fromLoad = fromLogLoad } );
            }
            return true;
        }

        public void ResolveBody ( Body resolvedBody ) => body = resolvedBody;
    }
}
