using EddiDataDefinitions;
using System;
using System.Collections.Generic;
using Utilities;

namespace EddiEvents
{
    [PublicAPI]
    public class StarScannedEvent ( DateTime timestamp, string scantype, Body star ) : Event( timestamp, NAME )
    {
        public const string NAME = "Star scanned";
        public const string DESCRIPTION = "Triggered when you complete a scan of a stellar body";
        public static readonly string[] SAMPLES =
        [
            @"{ ""timestamp"":""2024-07-07T00:48:43Z"", ""event"":""Scan"", ""ScanType"":""AutoScan"", ""BodyName"":""Jarnun A"", ""BodyID"":1, ""Parents"":[ {""Null"":0} ], ""StarSystem"":""Jarnun"", ""SystemAddress"":670685472153, ""DistanceFromArrivalLS"":0.000000, ""StarType"":""M"", ""Subclass"":2, ""StellarMass"":0.421875, ""Radius"":433159264.000000, ""AbsoluteMagnitude"":8.418655, ""Age_MY"":7088, ""SurfaceTemperature"":3205.000000, ""Luminosity"":""Va"", ""SemiMajorAxis"":11117656230926.513672, ""Eccentricity"":0.483479, ""OrbitalInclination"":-4.994122, ""Periapsis"":313.132410, ""OrbitalPeriod"":159647506475.448608, ""AscendingNode"":-123.046538, ""MeanAnomaly"":107.495399, ""RotationPeriod"":194834.763470, ""AxialTilt"":0.000000, ""WasDiscovered"":true, ""WasMapped"":false }",
            @"{ ""timestamp"":""2024-07-06T23:20:47Z"", ""event"":""Scan"", ""ScanType"":""Detailed"", ""BodyName"":""Clota 5"", ""BodyID"":25, ""Parents"":[ {""Star"":0} ], ""StarSystem"":""Clota"", ""SystemAddress"":3657265189586, ""DistanceFromArrivalLS"":2795.784839, ""StarType"":""Y"", ""Subclass"":3, ""StellarMass"":0.015625, ""Radius"":47013316.000000, ""AbsoluteMagnitude"":21.613907, ""Age_MY"":8306, ""SurfaceTemperature"":468.000000, ""Luminosity"":""V"", ""SemiMajorAxis"":815024501085.281372, ""Eccentricity"":0.029346, ""OrbitalInclination"":-0.085222, ""Periapsis"":229.707352, ""OrbitalPeriod"":460980045.795441, ""AscendingNode"":-48.364805, ""MeanAnomaly"":164.833198, ""RotationPeriod"":297177.801695, ""AxialTilt"":-1.145456, ""Rings"":[ { ""Name"":""Clota 5 A Ring"", ""RingClass"":""eRingClass_Rocky"", ""MassMT"":9.0255e+12, ""InnerRad"":9.7362e+07, ""OuterRad"":6.48e+08 } ], ""WasDiscovered"":true, ""WasMapped"":false }",
            @"{ ""timestamp"":""2024-07-06T23:20:45Z"", ""event"":""Scan"", ""ScanType"":""AutoScan"", ""BodyName"":""Clota"", ""BodyID"":0, ""StarSystem"":""Clota"", ""SystemAddress"":3657265189586, ""DistanceFromArrivalLS"":0.000000, ""StarType"":""K"", ""Subclass"":4, ""StellarMass"":0.738281, ""Radius"":597291968.000000, ""AbsoluteMagnitude"":6.286362, ""Age_MY"":8306, ""SurfaceTemperature"":4459.000000, ""Luminosity"":""Va"", ""RotationPeriod"":302171.893089, ""AxialTilt"":0.000000, ""Rings"":[ { ""Name"":""Clota A Belt"", ""RingClass"":""eRingClass_Rocky"", ""MassMT"":1.229e+14, ""InnerRad"":9.1571e+08, ""OuterRad"":2.1809e+09 }, { ""Name"":""Clota B Belt"", ""RingClass"":""eRingClass_Rocky"", ""MassMT"":1.4223e+15, ""InnerRad"":2.0215e+10, ""OuterRad"":5.1343e+11 } ], ""WasDiscovered"":true, ""WasMapped"":false }",
            @"{ ""timestamp"":""2024-07-05T00:52:35Z"", ""event"":""Scan"", ""ScanType"":""AutoScan"", ""BodyName"":""HIP 20567"", ""BodyID"":0, ""StarSystem"":""HIP 20567"", ""SystemAddress"":1659744799067, ""DistanceFromArrivalLS"":0.000000, ""StarType"":""F"", ""Subclass"":6, ""StellarMass"":1.500000, ""Radius"":900681792.000000, ""AbsoluteMagnitude"":3.517029, ""Age_MY"":2008, ""SurfaceTemperature"":7607.000000, ""Luminosity"":""V"", ""RotationPeriod"":113131.067938, ""AxialTilt"":0.000000, ""WasDiscovered"":true, ""WasMapped"":false }"
        ];

        // Variable names for this event should match the class property names for maximum compatibility with the BodyDetails() function in Cottle

        [PublicAPI("The absolute (bolometric) magnitude of the star that has been scanned")]
        public decimal? absolutemagnitude => star?.absolutemagnitude;

        [PublicAPI( "Estimated percentage (0–100) of stars of the same stellar class with absolute magnitude at or below this star's absolute magnitude, including equal values. Lower absolute magnitude means greater brightness. Null if undefined." )]
        public decimal? absolutemagnitudeprobability => star?.absolutemagnitudeprobability;

        [PublicAPI("The recorded age of the star that has been scanned, in millions of years. Zero means less than one million years old.")]
        public long? age => star?.age;

        [PublicAPI( "Estimated percentage (0–100) of stars of the same stellar class with recorded age at or below this star's age, including equal values. Age is recorded in millions of years; zero means less than one million years old. Null if undefined." )]
        public decimal? ageprobability => star?.ageprobability;

        [PublicAPI( "Estimated percentage (0–100) of stars of the same stellar class with recorded age at or above this star's age, including equal values. A smaller percentage means fewer comparable stars are this old or older. Age is recorded in millions of years; zero means less than one million years old. Null if undefined." )]
        public decimal? ageupperprobability => star?.ageupperprobability;

        [PublicAPI("Whether this star's scan data has already been registered with Universal Cartographics")]
        public bool? alreadydiscovered => star?.alreadydiscovered;

        [PublicAPI("The name of the star that has been scanned")]
        public string bodyname => star?.bodyname;

        [PublicAPI( "The numeric ID of the star that has been scanned" )]
        public long? bodyId => star?.bodyId;

        [PublicAPI( "The numeric system address of the system containing the scanned star" )]
        public ulong? systemAddress => star?.systemAddress;

        [PublicAPI("The apparent colour of the star that has been scanned")]
        public string chromaticity => star?.chromaticity;

        [PublicAPI("The average density of the star, in kg per cubic meter")]
        public decimal? density => star?.density;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with density at or below this body's density, including equal values. Null if undefined." )]
        public decimal? densityprobability => star?.densityprobability;

        [PublicAPI("The distance in LS from the main star")]
        public decimal? distance => star?.distance;

        [PublicAPI("The orbital eccentricity of the star")]
        public decimal? eccentricity => star?.eccentricity;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with orbital eccentricity at or below this body's eccentricity, including equal values. Null if undefined." )]
        public decimal? eccentricityprobability => star?.eccentricityprobability;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with orbital eccentricity at or above this body's eccentricity, including equal values. A smaller percentage means fewer comparable bodies are this eccentric or more eccentric. Null if undefined." )]
        public decimal? eccentricityupperprobability => star?.eccentricityupperprobability;

        [PublicAPI("The estimated inner radius of the habitable zone of the scanned star, in light seconds, not considering other stars in the system")]
        public decimal? estimatedhabzoneinner => star?.estimatedhabzoneinner;

        [PublicAPI("The estimated outer radius of the habitable zone of the scanned star, in light seconds, not considering other stars in the system")]
        public decimal? estimatedhabzoneouter => star?.estimatedhabzoneouter;

        [PublicAPI("The estimated value of the current scan")]
        public long? estimatedvalue => star?.estimatedvalue;

        [PublicAPI("The orbital inclination of the star, in degrees")]
        public decimal? inclination => star?.inclination;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with orbital inclination at or below this body's reported angle in degrees, including equal values. Negative angles are compared as reported: -10 degrees is lower than -2 degrees, even though it is farther from zero. Null if undefined." )]
        public decimal? inclinationprobability => star?.inclinationprobability;

        [PublicAPI("The luminosity of the star that has been scanned")]
        public decimal? luminosity => star?.luminosity;

        [PublicAPI("The luminosity class of the star that has been scanned")]
        public string luminosityclass => star?.luminosityclass;

        [PublicAPI("True if the star is the main / primary star in the star system")]
        public bool? mainstar => star?.mainstar;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with mass at or below this body's mass, including equal values. Null if undefined." )]
        public decimal? massprobability => star?.massprobability;

        [PublicAPI("The orbital period in Earth days. Negative values describe retrograde motion.")]
        public decimal? orbitalperiod => star?.orbitalperiod;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with an orbital period at or below this body's reported orbital period in Earth days, including equal values. Negative periods describe retrograde motion; -10 is treated as lower than -2, not as a shorter cycle. Use orbitaldurationprobability to compare cycle lengths in either direction. Null if undefined." )]
        public decimal? orbitalperiodprobability => star?.orbitalperiodprobability;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with an orbital cycle this short or shorter in Earth days, ignoring direction and including equal cycle lengths in either direction. Periods of -10 days and 10 days both mean a ten-day cycle. Null if undefined." )]
        public decimal? orbitaldurationprobability => star?.orbitaldurationprobability;

        [PublicAPI("The argument of periapsis of the star, in degrees")]
        public decimal? periapsis => star?.periapsis;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with argument of periapsis at or below this body's value in degrees, including equal values. This is an ordinary numerical comparison, not an angular distance comparison. Null if undefined." )]
        public decimal? periapsisprobability => star?.periapsisprobability;

        [PublicAPI("The radius of the star that has been scanned, in kilometres")]
        public decimal? radius => star?.radius;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with radius at or below this body's radius, including equal values. Null if undefined." )]
        public decimal? radiusprobability => star?.radiusprobability;

        [PublicAPI("The star's rings")]
        public List<Ring> rings => star?.rings;

        [PublicAPI("The rotational period in Earth days. Negative values describe retrograde rotation.")]
        public decimal? rotationalperiod => star?.rotationalperiod;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with a rotational period at or below this body's reported rotational period in Earth days, including equal values. Negative periods describe retrograde rotation; -10 is treated as lower than -2, not as a shorter cycle. Use rotationaldurationprobability to compare cycle lengths in either direction. Null if undefined." )]
        public decimal? rotationalperiodprobability => star?.rotationalperiodprobability;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with a rotational cycle this short or shorter in Earth days, ignoring direction and including equal cycle lengths in either direction. Periods of -10 days and 10 days both mean a ten-day cycle. Null if undefined." )]
        public decimal? rotationaldurationprobability => star?.rotationaldurationprobability;

        [PublicAPI("The type of scan event (AutoScan, Basic, Detailed, NavBeacon, NavBeaconDetail)")]
        public string scantype { get; private set; } = scantype; // One of AutoScan, Basic, Detailed, NavBeacon, NavBeaconDetail
                                                     // AutoScan events are detailed scans triggered via proximity. 

        [PublicAPI("True if the star is scoopable (K, G, B, F, O, A, M)")]
        public bool scoopable => star?.scoopable ?? false;

        [PublicAPI("The semi major axis of the star's orbit, in light seconds")]
        public decimal? semimajoraxis => star?.semimajoraxis;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with semi-major axis at or below this body's semi-major axis in light seconds, including equal values. Null if undefined." )]
        public decimal? semimajoraxisprobability => star?.semimajoraxisprobability;

        [PublicAPI("The mass of the star that has been scanned, relative to Sol's mass")]
        public decimal? solarmass => star?.solarmass;

        [PublicAPI("The radius of the star that has been scanned, compared to Sol")]
        public decimal? solarradius => star?.solarradius;

        [PublicAPI("The stellar class of the star that has been scanned (O, G, etc)")]
        public string stellarclass => star?.stellarclass;

        [PublicAPI("The stellar sub class of the star that has been scanned (0 - 9, with 0 being hotter and 9 being cooler)")]
        public int? stellarsubclass => star?.stellarsubclass;

        [PublicAPI( "The name of the system containing the scanned body" )]
        public string systemname => star?.systemname;

        [PublicAPI("The temperature of the star that has been scanned")]
        public decimal? temperature => star?.temperature;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with temperature at or below this body's temperature, including equal values. Null if undefined." )]
        public decimal? tempprobability => star?.tempprobability;

        [PublicAPI("Axial tilt for the star, in degrees (only available if DSS equipped)")]
        public decimal? tilt => star?.tilt;

        [PublicAPI( "Estimated percentage (0–100) of bodies of the same planet type or stellar class with axial tilt at or below this body's reported angle in degrees, including equal values. Negative angles are compared as reported: -10 degrees is lower than -2 degrees, even though it is farther from zero. Null if undefined." )]
        public decimal? tiltprobability => star?.tiltprobability;

        // Deprecated, maintained for compatibility with user scripts

        [Obsolete("Use distance instead")]
        public decimal? distancefromarrival => distance;

        [Obsolete("Use bodyname instead")]
        public string name => bodyname;

        [Obsolete("Use inclination instead")]
        public decimal? orbitalinclination => inclination;

        [Obsolete("Use rotationalperiod instead")]
        public decimal? rotationperiod => rotationalperiod;

        // Variables below are not intended to be user facing

        public bool? alreadymapped => star?.alreadymapped;

        public DateTime? mapped => star?.mappedDateTime;

        public List<IDictionary<string, int>> parents => star?.parents ?? [ ];

        public DateTime? scanned => star?.scannedDateTime;

        public Body star { get; private set; } = star;
    }
}
