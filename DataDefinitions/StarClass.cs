using MathNet.Numerics.Distributions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using Utilities;

namespace EddiDataDefinitions
{
    /// <summary> Details of a star class </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class StarClass
    {
        static StarClass()
        {
            // Percentages are obtained from analysis of data dumps
            // Distribution parameters use Body units, e.g. semi-major axes in light seconds and axial tilts in degrees.
            // Mixtures combine population probabilities; they do not average stellar properties.
            // Single-bin properties use bounded uniforms (discrete for reported integer ages).

            // Main sequence stars
            O = new StarClass("O", "O (Blue-White) Star", "blue", 0.1834M, new Normal(-8.4550, 2.1942), new MixtureDistribution(0.937903422725, new LogNormal(3.12963061377, 0.284723807172), new LogNormal(4.24731109393, 0.220170925563)), new MixtureDistribution(0.903755807463, new LogNormal(1.94209452597, 0.174666501895), new LogNormal(4.75301015384, 0.530053050449)), new Normal(41212.5620, 7125.1786), new MixtureDistribution(0.691724232269, new DiscreteUniform(0, 0), new MixtureDistribution(0.327373528601, new LogNormal(0.649979746498, 0.0288675552728), new LogNormal(2.03266932356, 0.551104082699))), new Normal(134233.8846, 324608.1888), new Normal(25710.123676633521, 49853.721635370195), new Normal(0.1490, 0.1197), new Normal(-0.1118, 45.0957), new Normal(179.1174, 104.0169), new Normal(7.5061, 16.1527), new Normal(-1.183845396299307, 8.433938744325717), new Normal(39683.5446, 5775322.0368));
            B = new StarClass("B", "B (Blue-White) Star", "blue_white", 1.4560M, new Normal(-1.2921, 1.9796), new MixtureDistribution(0.852207338396, new LogNormal(1.37151441394, 0.288916534102), new LogNormal(2.17028747745, 0.632900810677)), new MixtureDistribution(0.979999999986, new LogNormal(0.921864164295, 0.261113599601), new LogNormal(5.79865595554, 1.06079833146)), new Normal(15840.2149, 5121.1246), new MixtureDistribution(0.0410847749923, new DiscreteUniform(0, 0), new MixtureDistribution(0.189597087243, new LogNormal(2.45234423865, 1.11082887373), new LogNormal(5.09715266717, 0.715892911019))), new Normal(344704.3158, 913919.3256), new Normal(21203.910876679496, 55230.148877856096), new Normal(0.1471, 0.1204), new Normal(-5.5085e-2, 44.7691), new Normal(179.6894, 103.6515), new Normal(1.8814, 10.9151), new Normal(-5.2508144176969163, 65.552101340917474), new Normal(189688.5973, 39409448.6809));
            A = new StarClass("A", "A (Blue-White) Star", "blue_white", 4.7231M, new Normal(2.6924, 0.5138), new MixtureDistribution(0.959819203418, new LogNormal(0.482776774034, 0.0765932891323), new LogNormal(0.822675964671, 0.0827268114912)), new LogNormal(0.309918889497, 0.0879470050264), new Normal(8130.6223, 915.2419), new MixtureDistribution(0.000114133258911, new DiscreteUniform(0, 0), new MixtureDistribution(0.236999933304, new LogNormal(5.91880944901, 1.07182289099), new LogNormal(7.37424038683, 0.413745020577))), new Normal(667764.2729, 1407608.1673), new Normal(23993.297717845224, 41739.504646367219), new Normal(0.1500, 0.1200), new Normal(0.1771, 45.0112), new Normal(179.5838, 103.7883), new Normal(1.1867, 2.8746), null, new Normal(10216.6301, 3265921.9741));
            G = new StarClass("G", "G (White-Yellow) Star", "yellow_white", 7.3987M, new Normal(5.1069, 0.4008), new MixtureDistribution(0.537302048992, new LogNormal(-0.163923280743, 0.0559338501227), new LogNormal(0.0214122787038, 0.0894207389447)), new LogNormal(-0.0499273914317, 0.0940968919309), new Normal(5542.6589, 226.6528), new MixtureDistribution(1.38198381322e-05, new DiscreteUniform(0, 0), new MixtureDistribution(0.846251447481, new LogNormal(7.7216928885, 0.894950735844), new LogNormal(9.3030591738, 0.128866932587))), new Normal(835803.0344, 1925153.7693), new Normal(27412.428596212183, 48729.413956908953), new Normal(0.1506, 0.1192), new Normal(0.1455, 45.1510), new Normal(178.9063, 104.0538), new Normal(3.8664, 2.0384), null, new Normal(2064.8964, 421.6909));
            F = new StarClass("F", "F (White) Star", "white", 9.5431M, new Normal(3.8300, 0.4698), new Gamma(52.059072459, 39.982007769), new LogNormal(0.157510543025, 0.10586346452), new Normal(6707.5279, 430.4878), new MixtureDistribution(6.50791841011e-05, new DiscreteUniform(0, 0), new MixtureDistribution(0.0967789787715, new LogNormal(6.30869787345, 1.16166089089), new LogNormal(7.47947224735, 0.628083267075))), new Normal(754992.6894, 1616817.7040), new Normal(26095.904275017256, 45400.1039396325), new Normal(0.1514, 0.1200), new Normal(-0.3446, 45.1041), new Normal(179.2635, 103.6452), new Normal(3.2169, 1.6456), null, new Normal(1560.1034, 334.7799));
            K = new StarClass("K", "K (Yellow-Orange) Star", "yellow_orange", 19.8426M, new Normal(6.5861, 0.6876), new Gamma(31.2010117772, 47.0882477888), new Gamma(63.1223812949, 81.9123866112), new Normal(4418.8893, 429.4767), new MixtureDistribution(1.76383151476e-07, new DiscreteUniform(0, 0), new Weibull(1.4033077176, 6531.7680276)), new Normal(889094.0075, 2035903.0155), new Normal(29490.983122803311, 54739.27787199647), new Normal(0.1492, 0.1199), new Normal(-6.4607e-2, 45.1440), new Normal(179.6191, 103.9237), new Normal(3.0940, 1.1331), null, new Normal(2821.3429, 669.8912));
            M = new StarClass("M", "M (Red dwarf) Star", "orange_red", 34.3706M, new Normal(9.5648, 1.0983), new Gamma(13.5974277053, 41.9547161995), new Gamma(30.5514980914, 62.212597155), new Normal(2798.9563, 465.8892), new ContinuousUniform(200.336809975, 13359.7268297), new Normal(1078299.6528, 2684999.8725), new Normal(31102.219669331877, 60894.052776310011), new Normal(0.1463, 0.1200), new Normal(4.3450e-2, 45.0180), new Normal(179.6047, 103.9123), new Normal(1.9912, 1.7259), null, new Normal(5484.0347, 1662.6711));

            // Brown dwarf stars
            L = new StarClass("L", "L (Brown dwarf) Star", null, 7.8959M, new Normal(12.9648, 0.8246), new LogNormal(-1.9856602055, 0.220056746302), new Gamma(45.9528146679, 157.355711873), new Normal(1657.0901, 201.1004), new ContinuousUniform(200.336809975, 13359.7268297), new Normal(938213.2182, 2667563.6741), new Normal(35457.483522175462, 72095.911765777579), new Normal(0.1410, 0.1192), new Normal(-0.2232, 44.7961), new Normal(180.4346, 104.0666), new Normal(1.1707, 0.8863), null, new Normal(11107.8391, 2908.0800));
            T = new StarClass("T", "T (Brown dwarf) Star", null, 3.7150M, new Normal(16.004, 1.1360), new Gamma(13.9156020813, 204.066781059), new Weibull(6.40424705553, 0.200258804993), new Normal(1057.8342, 164.6561), new ContinuousUniform(200.336809975, 13359.7268297), new Normal(923899.9637, 2879264.1381), new Normal(33770.847352809258, 73969.475127168815), new Normal(0.1363, 0.1188), new Normal(0.1625, 44.4773), new Normal(179.9514, 104.0567), new Normal(0.7980, 4.6342), null, new Normal(21125.0376, 6690.6589));
            Y = new StarClass("Y", "Y (Brown dwarf) Star", null, 2.2311M, new Normal(21.6191, 1.7406), new Weibull(2.46102897045, 0.0202481930017), new MixtureDistribution(0.75277970342, new LogNormal(-2.68934405177, 0.199446565426), new LogNormal(-2.23234289988, 0.118432581878)), new Normal(454.5517, 121.0346), new MixtureDistribution(0.864537380744, new LogNormal(7.56140515166, 0.963096542271), new LogNormal(9.33874485842, 0.105494813408)), new Normal(30618.0910, 593634.7381), new Normal(2799.9657425830574, 16976.242547062811), new Normal(5.4489e-2, 6.9789e-2), new Normal(3.9017e-2, 20.5480), new Normal(179.0760, 103.5028), new Normal(1.6996, 87.4808), new Normal(0.44304534466286039, 99.167535181242883), new Normal(74894.1913, 31745.0274));

            // White dwarf stars
            DAO = new StarClass("DAO", "White Dwarf (DAO) Star", null, 0M);
            DO = new StarClass("DO", "White Dwarf (DO) Star", null, 0M);
            DOV = new StarClass("DOV", "White Dwarf (DOV) Star", null, 0M);
            DX = new StarClass("DX", "White Dwarf (DX) Star", null, 0M);
            DBZ = new StarClass("DBZ", "White Dwarf (DBZ) Star", null, 4.6212e-4M, new Normal(9.2289, 0.7910), new LogNormal(-0.686765029226, 0.178562784348), new Gamma(42.1687368395, 3073.68318123), new Normal(18439.1493, 3144.4248), new LogNormal(8.87267573729, 0.194704372474), new Normal(1158971.8951, 2748448.6707), new Normal(12659.35216209622, 23107.763828449581), new Normal(0.1860, 0.1222), new Normal(7.6927, 50.6874), new Normal(167.8366, 111.8558), new Normal(0.9199, 0.3912), null, new Normal(456100655.1289, 216568472.7127));
            DQ = new StarClass("DQ", "White Dwarf (DQ) Star", null, 7.8396e-5M, new Normal(12.8552, 4.0487), new Normal(0.9141, 0.3696), new Normal(8.7890e-3, 5.7166e-3), new Normal(12498.6667, 7309.7840), new Normal(9109.2222, 3694.9320), new Normal(955721.7409, 1067383.5630), new Normal(24044.795011537113, 25892.41012416887), new Normal(0.2024, 0.1090), new Normal(-8.5979, 41.5963), new Normal(160.1997, 95.9973), new Normal(1067383.5629, 0.4157), new Normal(27971555749751.625, 102129103090227.59));
            DBV = new StarClass("DBV", "White Dwarf (DBV) Star',", null, 4.6707e-3M, new Normal(9.6290, 0.8904), new LogNormal(-0.770156360633, 0.184928612225), new Gamma(42.727364187, 2982.11024146), new Normal(16251.1878, 3060.9711), new Gamma(21.2829233293, 0.00230663810477), new Normal(1104002.7280, 2431844.1589), new Normal(25591.859542864353, 42019.446330099308), new Normal(0.1349, 0.1121), new Normal(3.8307, 45.7360), new Normal(179.1716, 104.6074), new Normal(0.9373, 0.4093), null, new Normal(382811019.4130, 234952364.7493));
            DAZ = new StarClass("DAZ", "White Dwarf (DAZ) Star", null, 1.9475e-3M, new Normal(9.3204, 1.0121), new Gamma(34.8281737312, 67.6645996357), new Gamma(44.2250999605, 3221.68763961), new Normal(18139.2930, 3380.8947), new LogNormal(8.86103192855, 0.184808772944), new Normal(1137766.0793, 2359711.2237), new Normal(25339.612624635174, 39074.369996376692), new Normal(0.1488, 0.1232), new Normal(-3.0276, 41.9832), new Normal(176.2405, 101.2225), new Normal(1.0163, 0.5936), null, new Normal(714183796.6605, 3223923166.5304));
            D = new StarClass("D", "White Dwarf (D) Star", null, 4.5140e-3M, new Normal(11.6698, 1.8483), new Normal(0.4859, 9.9120e-2), new Normal(1.4100e-2, 2.1892e-3), new Normal(11040.4501, 4634.5036), new Normal(10592.8930, 1972.0722), new Normal(1215541.5700, 2701452.2651), new Normal(24502.332497836491, 43539.664404056159), new Normal(0.1581, 0.1196), new Normal(2.5428, 47.1292), new Normal(176.5749, 101.4257), new Normal(0.9674, 0.3823), new Normal(3.596799854713256, 90.258041466958574), new Normal(514131448.1576, 2811823682.7295));
            DAV = new StarClass("DAV", "White Dwarf (DAV) Star", null, 1.4107e-2M, new Normal(9.6115, 0.8684), new LogNormal(-0.777574418648, 0.184025517973), new Gamma(43.6414751034, 3025.41345638), new Normal(16439.4053, 3055.8190), new Gamma(21.4566037671, 0.00231419505504), new Normal(1110785.5855, 2559411.1899), new Normal(21573.42391911017, 39179.809707201275), new Normal(0.1484, 0.1199), new Normal(-8.8104e-2, 45.8943), new Normal(175.9063, 103.4433), new Normal(0.9355, 0.3916), new Normal(-128.62329542891851, 0.20746801761687109), new Normal(369264965.5077, 243511402.4034));
            DCV = new StarClass("DCV", "White Dwarf (DCV) Star", null, 1.6702e-2M, new Normal(11.8480, 0.6247), new Gamma(30.9631870204, 63.4925571989), new LogNormal(-4.27518784949, 0.151484169717), new Normal(9796.7916, 1141.6063), new MixtureDistribution(0.708672515902, new LogNormal(9.19815968873, 0.101671673048), new LogNormal(9.40879776107, 0.0288675146431)), new Normal(1095292.4572, 2498911.7625), new Normal(21821.229694763202, 39562.147172576537), new Normal(0.1443, 0.1165), new Normal(-1.7272, 45.6747), new Normal(182.0218, 104.7879), new Normal(0.9476, 0.3974), new Normal(13.390023672207338, 104.91430186640504), new Normal(393456191.6603, 236134688.9734));
            DAB = new StarClass("DAB", "White Dwarf (DAB) Star", null, 5.4828e-2M, new Normal(11.1990, 1.2322), new Gamma(30.1971783068, 62.6978691597), new Gamma(43.424408203, 3061.91442469), new Normal(12061.2517, 3439.9123), new Normal(10221.1607412, 1690.73957595), new Normal(1106033.9294, 2479477.9333), new Normal(25406.329564234071, 44129.987063334331), new Normal(0.1437, 0.1230), new Normal(-9.6205, 45.3002), new Normal(182.5184, 108.1781), new Normal(0.9431, 0.4029), null, new Normal(390415523.5837, 237931708.9277));
            DB = new StarClass("DB", "White Dwarf (DB) Star", null, 2.2595e-2M, new Normal(9.6200, 0.8649), new LogNormal(-0.776939087696, 0.183727970708), new Gamma(43.9721032421, 3049.41403318), new Normal(16440.3231, 3081.3114), new Gamma(21.6719845438, 0.00233711728739), new Normal(1159293.3442, 2545237.3765), new Normal(28413.332391630745, 37959.094304502883), new Normal(0.1121, 9.6670e-2), new Normal(-5.2186, 40.2297), new Normal(177.7932, 108.3856), new Normal(0.9500, 0.5422), null, new Normal(350312527.7430, 350312527.7430));
            DA = new StarClass("DA", "White Dwarf (DA) Star", null, 0.1276M, new Normal(10.0551, 1.221), new LogNormal(-0.769560716167, 0.184570916527), new Gamma(43.4336058735, 3023.7061606), new Normal(14969.1778, 3777.3808), new Normal(9536.8533155, 1935.38618376), new Normal(1125793.1358, 2520500.8386), new Normal(20047.616991574352, 43103.434422026592), null, null, null, new Normal(0.9419, 0.4366), null, new Normal(371487890.8157, 237774782.0029));
            DC = new StarClass("DC", "White Dwarf (DC) Star", null, 0.1928M, new Normal(13.3273, 1.1815), new Gamma(32.0615755295, 63.5153246394), new Gamma(43.5266757256, 3147.67890843), new Normal(7381.2066, 1842.5083), new MixtureDistribution(0.358736666199, new LogNormal(9.24616665662, 0.100535075149), new LogNormal(9.42043039899, 0.0288675135075)), new Normal(1137943.8425, 2506046.0783), new Normal(23961.910316941929, 44320.157786454285), new Normal(0.1465, 0.1203), new Normal(0.3344, 44.0084), new Normal(183.0967, 102.6031), new Normal(0.9418, 0.4655), null, new Normal(424315218.5469, 244114720.47301));

            // Proto stars
            AEBE = new StarClass("AEBE", "Herbig Ae/Be Star", null, 0.1163M, new Normal(9.5380, 1.2857), new MixtureDistribution(0.499205450006, new LogNormal(1.6393925355, 0.11394849632), new LogNormal(2.51011913243, 0.962825887301)), new MixtureDistribution(0.499976833504, new LogNormal(-1.99253326534, 0.0750386046588), new LogNormal(-1.44407037905, 0.600653515691)), new Normal(4628.1680, 733.2804), new MixtureDistribution(0.0397875141606, new DiscreteUniform(0, 0), new DiscreteUniform(2, 2)), new Normal(238455.4183, 598722.1378), new Normal(28681.946666769749, 54698.908384984126), new Normal(0.1608, 0.1240), new Normal(0.7267, 43.8504), new Normal(181.9092, 104.2027), new Normal(7.9475e-2, 6.4660e-2), null, new Normal(3397333.5146, 1266732.6165));
            TTS = new StarClass("TTS", "T Tauri Star", null, 2.4201M, new Normal(12.4027, 5.6633), new MixtureDistribution(0.370648614596, new LogNormal(-3.58136580119, 0.689033233639), new LogNormal(-1.07407900532, 0.82799831336)), new MixtureDistribution(0.368202421149, new LogNormal(-2.17201097631, 0.436040708265), new LogNormal(-0.602480252601, 0.519471965494)), new Normal(2235.6449, 1799.1580), new MixtureDistribution(0.0127633920589, new DiscreteUniform(0, 0), new MixtureDistribution(0.12116672681267772, new DiscreteUniform(2, 2), new BetaScaled(0.80287090469119016, 1.146658873370584, 3.6692966676192444, 217.73711953656792))), new Normal(552237.0510, 1973269.4252), new Normal(17734.330614666698, 50238.604025143024), new Normal(0.1047, 0.1071), new Normal(-0.2773, 34.7394), new Normal(179.3374, 103.6242), new Normal(2.0343, 10.0648), new Normal(0.10665036398565143, 94.97348412088526), new Normal(18592.2340, 22950.8921));

            // Giant stars
            B_BlueWhiteSuperGiant = new StarClass("B_BlueWhiteSuperGiant", "B (Blue-White super giant) Star", "blue_white", 0M, null, new MixtureDistribution(0.152746474674, new LogNormal(2.14381542301, 0.145535678589), new LogNormal(4.05716055422, 0.322810441022)), new Normal(330.97206523, 141.479454716), null, new MixtureDistribution(0.843089231774, new DiscreteUniform(0, 0), new Weibull(2.30271660889, 112.702570079)));
            G_WhiteSuperGiant = new StarClass("G_WhiteSuperGiant", "G (White-Yellow super giant) Star", "yellow_white", 4.9307e-3M, new Normal(-3.0212, 0.9502), new Weibull(17.3838756014, 2.98425366085), new ContinuousUniform(40.4473043601, 44.7011844933), new Normal(5599.6067, 227.7230), new LogNormal(6.81793814245, 0.169645967933), new Normal(583797.4313, 1116559.9363), new Normal(27493.117669758492, 42566.006269835052), new Normal(0.1470, 0.1195), new Normal(-5.3075, 45.7029), new Normal(180.3232, 102.8751), new Normal(23.7534, 57.9751), null, new Normal(5.4819, 67.7240));
            M_RedSuperGiant = new StarClass("M_RedSuperGiant", "M (Red super giant) Star", "red", 4.6459e-3M, new Normal(-2.5554, 0.6366), new Weibull(36.804716925, 2.44920789502), new MixtureDistribution(0.398882681564, new ContinuousUniform(36.5982344437, 40.4473043601), new ContinuousUniform(40.4473043601, 44.7011844933)), new Normal(4643.1662, 745.0649), new Normal(1405.69138871, 166.243764954), new Normal(749591.2234, 1395061.6018), new Normal(24674.539048738345, 40315.145391385297), new Normal(0.1618, 0.1322), new Normal(-2.0251, 44.6415), new Normal(178.9133, 104.1287), new Normal(75.6222, 415.9329), new Normal(6.0790822063380343, 6.0045976929710276), new Normal(5.9106e-2, 3.9906e-2));
            F_WhiteSuperGiant = new StarClass("F_WhiteSuperGiant", "F (White super giant) Star", "white", 6.7792e-3M, new Normal(-3.7696, 1.4394), new MixtureDistribution(0.446038456923, new LogNormal(1.25379982913, 0.0685425207201), new LogNormal(1.48404262621, 0.0288675140145)), new MixtureDistribution(0.245633490435, new ContinuousUniform(40.4473043601, 44.7011844933), new ContinuousUniform(44.7011844933, 49.4024491055)), new Normal(6465.9952, 889.7577), new MixtureDistribution(0.410013543387, new LogNormal(5.76702947941, 0.137849489606), new LogNormal(6.37384569544, 0.179426109919)), new Normal(546269.4507, 1085797.9185), new Normal(29703.209857368831, 46499.261776988402), new Normal(0.1515, 0.1181), new Normal(-0.5819, 46.4306), new Normal(186.2737, 102.8597), new Normal(35.5550, 81.4572), new Normal(-28.45308410619668, 60.968438979870903), new Normal(3.3610, 19.8130));
            K_OrangeGiant = new StarClass("K_OrangeGiant", "K (Yellow-Orange giant) Star", "yellow_orange", 6.4396e-2M, new Normal(-0.2758, 1.5275), new LogNormal(0.528239994449, 0.0466535850222), new MixtureDistribution(0.438003941946, new ContinuousUniform(33.1154519587, 36.5982344437), new ContinuousUniform(36.5982344437, 40.4473043601)), new Normal(4223.4790, 325.3952), new MixtureDistribution(0.639197510595, new LogNormal(8.06775926537, 0.15524804157), new LogNormal(7.99729955072, 0.0288675157019)), new Normal(975659.6948, 3065550.2861), null, null, null, null, new Normal(39.9008, 42.8250), null, new Normal(303.0301, 902.8853));
            A_BlueWhiteSuperGiant = new StarClass("A_BlueWhiteSuperGiant", "A (Blue-White super giant) Star", "blue_white", 3.1226e-2M, new Normal(-9.1858, 4.4672), new MixtureDistribution(0.858695091405, new LogNormal(1.71940061414, 0.0953797041707), new LogNormal(3.9961419745, 0.460136909958)), new MixtureDistribution(0.862843854426, new LogNormal(3.87166404281, 0.0288675135007), new LogNormal(5.95300837049, 0.428274485653)), new Normal(16387.9706, 7462.0295), new MixtureDistribution(0.135790431617, new DiscreteUniform(0, 0), new MixtureDistribution(0.96266015873, new LogNormal(5.70667179648, 0.219640653353), new LogNormal(5.00881483943, 0.774487561624))), new Normal(210070.2103, 544613.7130), new Normal(24488.759567716144, 46624.312375817746), new Normal(0.1588, 0.1285), new Normal(0.8903, 46.1076), new Normal(181.8246, 99.8729), new Normal(86.5242, 69.6737), null, new Normal(153339.8823, 3408197.4065));
            M_RedGiant = new StarClass("M_RedGiant", "M (Red giant) Star", "red", 0.1637M, new Normal(6.9335, 4.8211), new MixtureDistribution(0.739317135164, new LogNormal(-1.2899237197, 0.0690413092748), new LogNormal(0.0813005379352, 0.113644162713)), new MixtureDistribution(0.739315427801, new LogNormal(-0.723276021701, 0.0290534120263), new LogNormal(3.43533002703, 0.0520696403043)), new Normal(2429.3432, 230.5779), new BetaScaled(1.0553894507827228, 0.79201487792245906, 221.40641620418717, 13138.320413457686), new Normal(1072124.3879, 2588950.7977), new Normal(35279.787918651411, 66895.084306723613), new Normal(0.1420, 0.1212), new Normal(1.5043, 44.3672), new Normal(180.2272, 104.7395), new Normal(42.4517, 64.9349), null, new Normal(4190.7421, 1555.3823));

            // Wolf-Rayet stars
            W = new StarClass("W", "Wolf-Rayet Star", null, 3.1771e-4M, new Normal(-5.7707, 6.5439), new Normal(1.2379, 0.4688), new Normal(6.3622, 2.1490), new Normal(109647.8000, 51422.2262), new Normal(8158.3067, 3616.1604), new Normal(1088441.7564, 2013377.5842), new Normal(31328.218935931269, 43617.359448899442), new Normal(0.1681, 0.1192), new Normal(-8.7813, 44.9720), new Normal(193.1803, 102.3475), new Normal(17.3861, 12.8196), new Normal(2.8689142717790581, 8.5313415694979575), new Normal(21.2786, 27.2465));
            WO = new StarClass("WO", "Wolf-Rayet O Star", null, 3.0368e-2M, new Normal(-5.7012, 4.5963), new MixtureDistribution(0.738042696742, new LogNormal(4.38429180753, 0.161733688682), new LogNormal(4.70253412451, 0.0288675135695)), new MixtureDistribution(0.643996076343, new LogNormal(1.64062849991, 0.280183307353), new LogNormal(2.13793215484, 0.100424230828)), new Normal(35732.1662, 18889.7295), new DiscreteUniform(0, 0), new Normal(93211.1211, 195417.7830), null, null, null, null, new Normal(2.4226, 0.8050), null, new Normal(1191.7744, 1402.3804));
            WN = new StarClass("WN", "Wolf-Rayet N Star", null, 9.6675e-3M, new Normal(-5.6953, 4.6679), new ContinuousUniform(36.5982344437, 121.510417519), new MixtureDistribution(0.628119509746, new LogNormal(1.63984136202, 0.280274484673), new LogNormal(2.13114698035, 0.103489379229)), new Normal(35197.0518, 19537.9707), new MixtureDistribution(0.994053250439, new DiscreteUniform(0, 0), new DiscreteUniform(2, 2)), new Normal(90586.5828, 202444.2051), new Normal(25959.276765202914, 50270.939535135607), new Normal(0.1536, 0.1197), new Normal(-3.4974, 44.5403), new Normal(180.0902, 105.6131), new Normal(2.4593, 1.1676), null, new Normal(1072.5309, 1330.4830));
            WNC = new StarClass("WNC", "Wolf-Rayet NC Star", null, 1.0014e-2M, new Normal(-5.6767, 4.4937), new ContinuousUniform(36.5982344437, 121.510417519), new MixtureDistribution(0.687412806937, new LogNormal(1.66508068476, 0.285714388596), new LogNormal(2.1573373747, 0.0858742947596)), new Normal(35889.3904, 19223.2174), new MixtureDistribution(0.995219885277, new DiscreteUniform(0, 0), new DiscreteUniform(2, 2)), new Normal(101661.9124, 234380.0432), new Normal(26087.02198986497, 46520.718982693361), new Normal(0.1499, 0.1181), new Normal(0.5864, 47.4476), new Normal(181.3716, 104.6943), new Normal(2.4668, 1.3747), null, new Normal(1046.4698, 1294.5276));
            WC = new StarClass("WC", "Wolf-Rayet C Star", null, 1.3583e-2M, new Normal(-5.8631, 4.3224), new MixtureDistribution(0.503071757854, new LogNormal(3.80510828524, 0.0467463821358), new LogNormal(3.99933036948, 0.0288675135745)), new MixtureDistribution(0.65356325146, new LogNormal(1.6433392732, 0.28036857837), new LogNormal(2.14050110735, 0.0994254964817)), new Normal(36451.9228, 19666.7883), new MixtureDistribution(0.982571428571, new DiscreteUniform(0, 0), new DiscreteUniform(2, 2)), new Normal(99724.5033, 232516.3450), new Normal(28780.899315404462, 54278.945958907614), new Normal(0.1490, 0.1206), new Normal(1.0021, 45.7077), new Normal(181.2468, 104.0646), new Normal(2.5201, 1.7086), null, new Normal(658.6533, 740.4629));

            // Late sequence stars
            MS = new StarClass("MS", "MS-type Star", null, 3.5793e-2M, new Normal(0.1571, 0.4188), new MixtureDistribution(0.566126727882, new LogNormal(0.00661541098607, 0.0288675213633), new LogNormal(0.185151036948, 0.103253415553)), new LogNormal(3.43753390804, 0.0520363885189), new Normal(3045.1761, 229.0416), new MixtureDistribution(0.417908078418, new LogNormal(8.87713732302, 0.269661644158), new LogNormal(9.31365906315, 0.10704501048)), new Normal(857421.8320, 1758463.5428), new Normal(24380.575330580468, 40718.790361030362), new Normal(0.1542, 0.1204), new Normal(-0.1486, 45.0807), new Normal(181.8764, 103.4754), new Normal(115.5589, 28.3344), null, new Normal(6.8523e-2, 1.4679e-3));
            S = new StarClass("S", "S-type Star", null, 3.7539e-2M, new Normal(0.1585, 0.4353), new MixtureDistribution(0.558374553988, new LogNormal(0.00606577775818, 0.0288675170011), new LogNormal(0.186243351461, 0.104473627743)), new LogNormal(3.4378031589, 0.0525832286924), new Normal(3046.8202, 246.0410), new MixtureDistribution(0.419386636655, new LogNormal(8.86983158959, 0.271941100972), new LogNormal(9.31243279033, 0.109246582992)), new Normal(891556.1526, 1809579.0565), new Normal(26076.592789882794, 43192.606576898113), new Normal(0.1569, 0.1224), new Normal(1.3237, 44.3526), new Normal(181.3828, 103.5767), new Normal(115.7976, 28.9487), null, new Normal(6.8355e-2, 3.3666e-3));

            // Carbon stars
            CS = new StarClass("CS", "CS Star", null, 0M);
            CH = new StarClass("CH", "CH Star", null, 0M);
            CHd = new StarClass("CHd", "CHd Star", null, 0M);
            CN = new StarClass("CN", "CN Star", null, 2.3824e-2M, new Normal(0.6428, 6.6840e-2), new ContinuousUniform(0.904837418036, 1), new ContinuousUniform(27.1126389207, 29.9641000474), new Normal(2793.0654, 32.9817), new DiscreteUniform(12089, 13359), new Normal(906408.8017, 1870324.5639), new Normal(25508.026739179877, 44371.904582538096), new Normal(0.1486, 0.1169), new Normal(-1.1287, 45.3480), new Normal(180.9031, 101.8753), new Normal(117.4473, 19.6791), null, new Normal(7.0527e-2, 3.3368e-4));
            CJ = new StarClass("CJ", "CJ Star", null, 2.9873e-3M, new Normal(0.6452, 6.7451e-2), new ContinuousUniform(0.904837418036, 1), new ContinuousUniform(27.1126389207, 29.9641000474), new Normal(2792.5595, 32.5797), new DiscreteUniform(12089, 13359), new Normal(880840.7829, 1819463.2659), new Normal(26097.25158793361, 43465.861596526789), new Normal(0.1637, 0.1157), new Normal(1.4396, 44.1753), new Normal(178.1415, 99.5373), new Normal(116.6318, 18.7382), null, new Normal(7.0544e-2, 3.3807e-3));
            C = new StarClass("C", "C Star", null, 6.7668e-4M, new Normal(0.7140, 2.0102), new Normal(1.2418, 0.5164), new Normal(75.2803, 42.6220), new Normal(2240.4675, 1050.9834), new Normal(11524.3506, 2253.7199), new Normal(1012280.8736, 1942698.5229), new Normal(26284.528083307323, 43731.481842962778), new Normal(0.1711, 0.1328), new Normal(0.6793, 41.9012), new Normal(175.0839, 117.1690), new Normal(147.6019, 110.3984), new Normal(-3.9657273789979928, 0.82259550646932289), new Normal(3.1400e-2, 6.3184e-2));

            // Compact stars
            N = new StarClass("N", "Neutron Star", null, 4.7256M, new Normal(4.8352, 0.4062), new MixtureDistribution(0.862370530641, new LogNormal(-0.409274593197, 0.176820998221), new LogNormal(0.54615073212, 0.2386259984)), new MixtureDistribution(0.131043919789, new LogNormal(-11.334864734, 0.0735657224306), new LogNormal(-11.007292026, 0.0535824133992)), new Normal(5513871.4142, 8066331.3790), new LogNormal(8.6259023393, 0.738507585223), new Normal(1035553.3541, 2180569.5099), new Normal(24892.554238796361, 43414.813407140347), new Normal(0.1514, 0.1209), new Normal(0.3736, 44.8805), new Normal(179.6551, 103.6221), new Normal(195399.3299, 208382562.4237), null, new Normal(5.0945, 7.7931));
            H = new StarClass("H", "Black Hole", null, 0.4975M, null, new MixtureDistribution(0.204940047526, new LogNormal(0.994717984683, 0.0288675185683), new LogNormal(2.07516815205, 0.783741156915)), new MixtureDistribution(0.215554535849, new LogNormal(-11.3687432656, 0.0604872733633), new LogNormal(-10.2842021842, 0.783527032599)), null, new Normal(7341.21652644, 4380.30557661), new Normal(355982.3056, 849188.4918), new Normal(19999.812333282847, 42309.268308551349), new Normal(0.1481, 0.1191), new Normal(-0.3157, 45.7025), new Normal(179.8994, 104.1987), new Normal(1.2929e-6, 9.6806e-7), null, new Normal(1.5814e18, 1.2975e18));
            SuperMassiveBlackHole = new StarClass("SuperMassiveBlackHole", "Supermassive Black Hole", null, 0M);

            // Exotic stellar entities
            X = new StarClass("X", "X", null, 0M);
            RoguePlanet = new StarClass("RoguePlanet", "RoguePlanet", null, 0M);
            Nebula = new StarClass("Nebula", "Nebula", null, 0M);
            StellarRemnantNebula = new StarClass("StellarRemnantNebula", "StellarRemnantNebula", null, 0M);
        }

        public static readonly StarClass O;
        public static readonly StarClass B;
        public static readonly StarClass A;
        public static readonly StarClass F;
        public static readonly StarClass G;
        public static readonly StarClass K;
        public static readonly StarClass M;
        public static readonly StarClass L;
        public static readonly StarClass T;
        public static readonly StarClass Y;
        public static readonly StarClass DAO;
        public static readonly StarClass DO;
        public static readonly StarClass DOV;
        public static readonly StarClass DX;
        public static readonly StarClass DBZ;
        public static readonly StarClass DQ;
        public static readonly StarClass DBV;
        public static readonly StarClass DAZ;
        public static readonly StarClass D;
        public static readonly StarClass DAV;
        public static readonly StarClass DCV;
        public static readonly StarClass DAB;
        public static readonly StarClass DB;
        public static readonly StarClass DA;
        public static readonly StarClass DC;
        public static readonly StarClass AEBE;
        public static readonly StarClass TTS;
        public static readonly StarClass B_BlueWhiteSuperGiant;
        public static readonly StarClass G_WhiteSuperGiant;
        public static readonly StarClass M_RedSuperGiant;
        public static readonly StarClass F_WhiteSuperGiant;
        public static readonly StarClass K_OrangeGiant;
        public static readonly StarClass A_BlueWhiteSuperGiant;
        public static readonly StarClass M_RedGiant;
        public static readonly StarClass W;
        public static readonly StarClass WO;
        public static readonly StarClass WN;
        public static readonly StarClass WNC;
        public static readonly StarClass WC;
        public static readonly StarClass MS;
        public static readonly StarClass S;
        public static readonly StarClass CS;
        public static readonly StarClass CH;
        public static readonly StarClass CHd;
        public static readonly StarClass CN;
        public static readonly StarClass CJ;
        public static readonly StarClass C;
        public static readonly StarClass N;
        public static readonly StarClass H;
        public static readonly StarClass SuperMassiveBlackHole;
        public static readonly StarClass X;
        public static readonly StarClass RoguePlanet;
        public static readonly StarClass Nebula;
        public static readonly StarClass StellarRemnantNebula;
        
        // Scan habitable zone constants
        public const double maxHabitableTempKelvin = 315;
        public const double minHabitableTempKelvin = 223.15;

        public class Chromaticity ( string edname )
            : ResourceBasedLocalizedEDName<StarClass.Chromaticity>( edname, edname )
        {
            static Chromaticity()
            {
                resourceManager = Properties.StarColors.ResourceManager;
                resourceManager.IgnoreCase = false;
                missingEDNameHandler = (edname) => new Chromaticity(edname);

                var blue = new Chromaticity("blue");
                var blue_white = new Chromaticity("blue_white");
                var orange_red = new Chromaticity("orange_red");
                var red = new Chromaticity("red");
                var yellow_orange = new Chromaticity("yellow_orange");
                var yellow_white = new Chromaticity("yellow_white");
                var white = new Chromaticity("white");
            }

            // dummy used to ensure that the static constructor has run
            public Chromaticity() : this("")
            { }
        }

        private static readonly List<StarClass> CLASSES = [ ];

        [JsonRequired]
        public string edname { get; private set; }

        public string name { get; private set; }

        public Chromaticity chromaticity { get; private set; }

        [PublicAPI( "Estimated percentage (0–100) of stars belonging to this stellar class. This is class frequency, not a within-class measurement probability. Undefined when the estimate is unavailable; zero is valid. Returned without deliberate rounding." )]
        public decimal? percentage { get; private set; }

        public IUnivariateDistribution absolutemagnitudedistribution { get; private set; }

        public IUnivariateDistribution massdistribution { get; private set; }

        public IUnivariateDistribution radiusdistribution { get; private set; }

        public IUnivariateDistribution tempdistribution { get; private set; }

        public IUnivariateDistribution agedistribution { get; private set; }

        public IUnivariateDistribution orbitalperioddistribution { get; private set; }

        public IUnivariateDistribution semimajoraxisdistribution { get; private set; }

        public IUnivariateDistribution eccentricitydistribution { get; private set; }

        public IUnivariateDistribution inclinationdistribution { get; private set; }

        public IUnivariateDistribution periapsisdistribution { get; private set; }

        public IUnivariateDistribution rotationalperioddistribution { get; private set; }

        public IUnivariateDistribution tiltdistribution { get; private set; }

        public IUnivariateDistribution densitydistribution { get; private set; }

        private StarClass(string edname, string name, string chromaticityEdName, decimal? percentage = null, IUnivariateDistribution absolutemagnitudedistribution = null, IUnivariateDistribution massdistribution = null, IUnivariateDistribution radiusdistribution = null, IUnivariateDistribution tempdistribution = null, IUnivariateDistribution agedistribution = null, IUnivariateDistribution orbitalperioddistribution = null, IUnivariateDistribution semimajoraxisdistribution = null, IUnivariateDistribution eccentricitydistribution = null, IUnivariateDistribution inclinationdistribution = null, IUnivariateDistribution periapsisdistribution = null, IUnivariateDistribution rotationalperioddistribution = null, IUnivariateDistribution tiltdistribution = null, IUnivariateDistribution densitydistribution = null)
        {
            this.edname = edname;
            this.name = name;
            this.percentage = percentage;
            this.absolutemagnitudedistribution = absolutemagnitudedistribution;
            this.massdistribution = massdistribution;
            this.radiusdistribution = radiusdistribution;
            this.tempdistribution = tempdistribution;
            this.agedistribution = agedistribution;
            this.orbitalperioddistribution = orbitalperioddistribution;
            this.semimajoraxisdistribution = semimajoraxisdistribution;
            this.eccentricitydistribution = eccentricitydistribution;
            this.inclinationdistribution = inclinationdistribution;
            this.periapsisdistribution = periapsisdistribution;
            this.rotationalperioddistribution = rotationalperioddistribution;
            this.tiltdistribution = tiltdistribution;
            this.densitydistribution = densitydistribution;
            this.chromaticity = Chromaticity.FromEDName(chromaticityEdName);

            CLASSES.Add(this);
        }

        public static StarClass FromName(string from)
        {
            return CLASSES.FirstOrDefault(v => v.name == from);
        }

        public static StarClass FromEDName(string from)
        {
            if (from == null)
            {
                return null;
            }
            return CLASSES.FirstOrDefault(v => v.edname == from);
        }

        /// <summary>
        /// Convert radius in m in to stellar radius
        /// </summary>
        public static decimal? solarradius(decimal? radiusKm)
        {
            return radiusKm == null ? null : radiusKm * 1000 / Constants.solarRadiusMeters;
        }

        /// <summary>
        /// Convert absolute magnitude in to luminosity
        /// </summary>
        public static decimal? luminosity(decimal? absoluteMagnitude)
        {
            return absoluteMagnitude == null ? null : (decimal?)Math.Pow(Math.Pow(100, 0.2), (Constants.solAbsoluteMagnitude - (double)absoluteMagnitude));
        }

        public static decimal temperature(decimal luminosity, decimal radius)
        {
            return (decimal)Math.Pow((double)luminosity * Constants.solLuminosity /
                (4 * Math.PI * Math.Pow((double)radius, 2) * Constants.stefanBoltzmann), 0.25);
        }

        public static decimal DistanceFromStarForTemperature(double targetTempKelvin, double stellarRadiusKilometers, double stellarTemperatureKelvin)
        {
            // Derived from Jackie Silver's Habitable Zone Calculator (https://forums.frontier.co.uk/showthread.php?t=127522&highlight=), used with permission
            var top = Math.Pow(stellarRadiusKilometers * 1000, 2.0) * Math.Pow(stellarTemperatureKelvin, 4.0);
            var bottom = 4.0 * Math.Pow(targetTempKelvin, 4.0);
            var distanceMeters = Math.Pow(top / bottom, 0.5);
            var distancels = distanceMeters / Constants.lightSpeedMetersPerSecond;
            return Convert.ToDecimal(distancels);
        }
    }
}
