<Query Kind="Program">
  <Connection>
    <ID>e34b0eb3-dca3-44a7-a425-2099814c6c2d</ID>
    <NamingServiceVersion>3</NamingServiceVersion>
    <Persist>true</Persist>
    <Driver Assembly="(internal)" PublicKeyToken="no-strong-name">LINQPad.Drivers.EFCore.DynamicDriver</Driver>
    <AllowDateOnlyTimeOnly>true</AllowDateOnlyTimeOnly>
    <SqlSecurity>true</SqlSecurity>
    <Server>localhost</Server>
    <UserName>postgres</UserName>
    <DisplayName>neba-website (localhost)</DisplayName>
    <Database>bowlneba</Database>
    <DriverData>
      <EncryptSqlTraffic>True</EncryptSqlTraffic>
      <PreserveNumeric1>True</PreserveNumeric1>
      <EFProvider>Npgsql.EntityFrameworkCore.PostgreSQL</EFProvider>
      <ExtraCxOptions>Include Error Detail=true;</ExtraCxOptions>
      <Port>19630</Port>
    </DriverData>
  </Connection>
  <NuGetReference>Microsoft.Data.SqlClient</NuGetReference>
  <Namespace>System.Net.Http</Namespace>
  <Namespace>System.Net.Http.Json</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

using Microsoft.Data.SqlClient;

// Match play (docs/plans/match-play.md, #315). Restates parts of Neba.Api; this script cannot reference it.
//
// 1. Copies 2019-2025 match play rows into historical.match_play_results (inserts missing rows only).
// 2. Asks the website to sync each singles match play tournament ending 2026 or later.
// 3. Records a forfeit reason you type in.
// 4. Sets eliminator and Masters seeds from pasted Roll-Call lists.
// 5. Reports rounds that break the match play rules.
//
// Commit = false writes nothing and posts nothing. Safe to run again. All writes are one transaction.
// Point the saved connection and BaseUrl at the same environment.
// The output and RollCalls hold bowler names: clear RollCalls before committing this file.

const bool Commit = false;
const bool RequestSync = true;   // only honored with Commit
const string BaseUrl = "https://api.bowlneba.com/";

const int Invitational = 5;
const int Masters = 6;
const int Eliminator = 1;
const int RoundRobin = 999;

// Forfeit details are typed in when run. Never write them into this file: the repository is public.

// The rule check pairs rows by id. Rows entered out of order: row id => the row id it belongs after.
static readonly Dictionary<int, int> EnteredLate = new()
{
	[272] = 242,   // tournament 1, round 56: match 10
	[36666] = 36348,   // tournament 129, round 16: match 4
};

// Tournaments with a whole round out of bracket order, but later rounds paired by id: every round is paired by id.
static readonly HashSet<int> PairedById = [12, 104];

// Brackets whose first round was an eliminator, though the Software does not mark them as one.
static readonly HashSet<int> EliminatorFirstRound = [34, 35, 36, 37, 38, 39, 105];

// Eliminators whose full first round cut to the next round's size, not half (40 to 32). Run that way, so kept.
static readonly HashSet<int> ShortCutFirstRound = [88];

// Rounds entered in another order (by seed): every row id of the round, listed in bracket order.
static readonly Dictionary<int, int> BracketOrder = new int[][]
{
	// tournament 23, round 40: groups of three
	[
		7430, 7438, 7415,  7423, 7431, 7422,  7427, 7435, 7418,  7426, 7434, 7419,
		7429, 7437, 7416,  7424, 7432, 7421,  7428, 7436, 7417,  7425, 7433, 7420,
	],
	// tournament 23, round 32: matches
	[
		7439, 7455,  7454, 7456,  7446, 7457,  7447, 7458,  7442, 7459,  7451, 7460,  7443, 7461,  7450, 7462,
		7440, 7463,  7453, 7464,  7445, 7465,  7448, 7466,  7441, 7467,  7452, 7468,  7444, 7469,  7449, 7470,
	],
	// tournament 24, round 16: matches
	[
		7781, 7796,  7788, 7789,  7784, 7793,  7785, 7792,  7782, 7795,  7787, 7790,  7783, 7794,  7786, 7791,
	],
	// tournament 25, round 16: matches
	[
		7943, 7958,  7950, 7951,  7946, 7955,  7947, 7954,  7944, 7957,  7949, 7952,  7945, 7956,  7948, 7953,
	],
	// tournament 26, round 40: groups of three
	[
		8212, 8220, 8197,  8205, 8213, 8204,  8209, 8217, 8200,  8208, 8216, 8201,
		8211, 8219, 8198,  8206, 8214, 8203,  8210, 8218, 8199,  8207, 8215, 8202,
	],
	// tournament 26, round 32: matches
	[
		8247, 8248,  8243, 8244,  8237, 8238,  8233, 8234,  8249, 8250,  8235, 8236,  8225, 8226,  8222, 8221,
		8241, 8242,  8229, 8230,  8239, 8240,  8231, 8232,  8251, 8252,  8245, 8246,  8227, 8228,  8223, 8224,
	],
	// tournament 28, round 32: matches
	[
		8686, 8687,  8698, 8699,  8706, 8707,  8684, 8685,  8690, 8691,  8694, 8695,  8704, 8705,  8680, 8681,
		8688, 8689,  8702, 8703,  8710, 8711,  8682, 8683,  8692, 8693,  8696, 8697,  8700, 8701,  8708, 8709,
	],
	// tournament 29, round 12: matches
	[
		9185, 9189,  9182, 9186,  9184, 9188,  9183, 9187,
	],
	// tournament 30, round 32: matches
	[
		9326, 9327,  9322, 9323,  9332, 9333,  9320, 9321,  9348, 9349,  9334, 9335,  9346, 9347,  9330, 9331,
		9344, 9345,  9328, 9329,  9342, 9343,  9341, 9340,  9336, 9337,  9338, 9339,  9318, 9319,  9324, 9325,
	],
	// tournament 31, round 32: matches
	[
		9710, 9711,  9706, 9707,  9700, 9701,  9694, 9695,  9692, 9693,  9696, 9697,  9686, 9687,  9690, 9691,
		9702, 9703,  9712, 9713,  9682, 9683,  9708, 9709,  9684, 9685,  9698, 9699,  9688, 9689,  9704, 9705,
	],
	// tournament 34, round 16: matches
	[
		10680, 10681,  10682, 10683,  10684, 10685,  10676, 10677,  10670, 10671,  10674, 10675,  10672, 10673,  10678, 10679,
	],
	// tournament 35, round 16: matches
	[
		10950, 10951,  10964, 10965,  10956, 10957,  10958, 10959,  10952, 10953,  10962, 10963,  10954, 10955,  10960, 10961,
	],
	// tournament 36, round 32: matches
	[
		11372, 11373,  11366, 11367,  11368, 11369,  11374, 11375,  11384, 11385,  11390, 11391,  11394, 11395,  11386, 11387,
		11376, 11377,  11392, 11393,  11370, 11371,  11388, 11389,  11382, 11383,  11380, 11381,  11378, 11379,  11364, 11365,
	],
	// tournament 37, round 32: matches
	[
		11806, 11807,  11822, 11823,  11808, 11809,  11834, 11835,  11826, 11827,  11836, 11837,  11824, 11825,  11828, 11829,
		11810, 11811,  11814, 11815,  11830, 11831,  11832, 11833,  11816, 11817,  11820, 11821,  11812, 11813,  11818, 11819,
	],
	// tournament 38, round 32: matches
	[
		12226, 12227,  12216, 12217,  12214, 12215,  12234, 12235,  12218, 12219,  12220, 12221,  12230, 12231,  12228, 12229,
		12244, 12245,  12240, 12241,  12232, 12233,  12242, 12243,  12238, 12239,  12224, 12225,  12222, 12223,  12236, 12237,
	],
	// tournament 39, round 16: matches
	[
		12746, 12747,  12750, 12751,  12744, 12745,  12752, 12753,  12748, 12749,  12756, 12757,  12742, 12743,  12754, 12755,
	],
	// tournament 42, round 48: matches
	[
		13633, 13634,  13618, 13649,  13626, 13641,  13625, 13642,  13630, 13637,  13621, 13646,  13629, 13638,  13622, 13645,
		13632, 13635,  13619, 13648,  13627, 13640,  13624, 13643,  13631, 13636,  13620, 13647,  13628, 13639,  13623, 13644,
	],
	// tournament 42, round 32: matches
	[
		13659, 13660,  13676, 13677,  13675, 13674,  13656, 13655,  13657, 13658,  13667, 13668,  13669, 13670,  13678, 13679,
		13663, 13664,  13654, 13653,  13661, 13662,  13665, 13666,  13652, 13650,  13671, 13672,  13673, 13651,  13680, 13681,
	],
	// tournament 45, round 8: matches
	[
		14556, 14563,  14559, 14560,  14558, 14561,  14557, 14562,
	],
	// tournament 46, round 12: matches
	[
		14621, 14625,  14618, 14622,  14620, 14624,  14619, 14623,
	],
	// tournament 46, round 8: matches
	[
		14630, 14631,  14628, 14629,  14632, 14633,  14626, 14627,
	],
	// tournament 50, round 32: matches
	[
		15419, 15450,  15434, 15435,  15426, 15443,  15427, 15442,  15422, 15447,  15431, 15438,  15423, 15446,  15430, 15439,
		15420, 15449,  15433, 15436,  15425, 15444,  15428, 15441,  15421, 15448,  15432, 15437,  15424, 15445,  15429, 15440,
	],
	// tournament 51, round 16: matches
	[
		15733, 15734,  15739, 15740,  15737, 15738,  15747, 15748,  15743, 15744,  15735, 15736,  15745, 15746,  15741, 15742,
	],
	// tournament 52, round 32: matches
	[
		15949, 15950,  15963, 15964,  15955, 15956,  15965, 15966,  15971, 15972,  15969, 15970,  15961, 15962,  15947, 15948,
		15943, 15944,  15959, 15960,  15953, 15954,  15957, 15958,  15945, 15946,  15951, 15952,  15967, 15968,  15973, 15974,
	],
	// tournament 54, round 12: matches
	[
		16392, 16388,  16385, 16389,  16391, 16387,  16386, 16390,
	],
	// tournament 57, round 32: matches
	[
		17038, 17039,  17030, 17031,  17050, 17051,  17042, 17043,  17044, 17045,  17054, 17055,  17052, 17053,  17026, 17027,
		17028, 17029,  17046, 17047,  17024, 17025,  17040, 17041,  17034, 17035,  17036, 17037,  17032, 17033,  17048, 17049,
	],
	// tournament 60, round 32: matches
	[
		18193, 18194,  18195, 18196,  18205, 18206,  18219, 18220,  18191, 18192,  18217, 18218,  18189, 18190,  18199, 18200,
		18203, 18204,  18215, 18216,  18211, 18212,  18207, 18208,  18213, 18214,  18197, 18198,  18201, 18202,  18209, 18210,
	],
	// tournament 62, round 8: matches
	[
		19014, 19015,  19020, 19021,  19018, 19019,  19016, 19017,
	],
	// tournament 63, round 32: matches
	[
		19164, 19165,  19160, 19161,  19152, 19153,  19150, 19151,  19154, 19155,  19136, 19137,  19162, 19163,  19156, 19157,
		19146, 19147,  19138, 19139,  19166, 19167,  19158, 19159,  19148, 19149,  19140, 19141,  19144, 19145,  19142, 19143,
	],
	// tournament 64, round 16: matches
	[
		19487, 19488,  19479, 19480,  19477, 19478,  19489, 19490,  19481, 19482,  19483, 19484,  19485, 19486,  19475, 19476,
	],
	// tournament 65, round 32: matches
	[
		19730, 19729,  19719, 19720,  19741, 19742,  19744, 19743,  19746, 19745,  19735, 19736,  19731, 19732,  19727, 19728,
		19734, 19733,  19723, 19724,  19722, 19721,  19717, 19718,  19726, 19725,  19737, 19738,  19748, 19747,  19740, 19739,
	],
	// tournament 68, round 32: matches
	[
		20819, 20820,  20813, 20814,  20793, 20794,  20817, 20818,  20815, 20816,  20805, 20806,  20797, 20798,  20791, 20792,
		20801, 20802,  20803, 20804,  20807, 20808,  20821, 20822,  20795, 20796,  20809, 20810,  20811, 20812,  20799, 20800,
	],
	// tournament 75, round 32: matches
	[
		22402, 22403,  22408, 22409,  22378, 22379,  22380, 22381,  22406, 22407,  22396, 22397,  22382, 22383,  22386, 22387,
		22398, 22399,  22384, 22385,  22404, 22405,  22400, 22401,  22388, 22389,  22392, 22393,  22394, 22395,  22390, 22391,
	],
	// tournament 77, round 8: matches
	[
		22769, 22770,  22773, 22774,  22771, 22772,  22767, 22768,
	],
	// tournament 78, round 32: matches
	[
		22902, 22903,  22917, 22916,  22910, 22911,  22919, 22918,  22915, 22914,  22900, 22901,  22926, 22927,  22913, 22912,
		22928, 22929,  22920, 22921,  22925, 22924,  22906, 22907,  22908, 22909,  22898, 22899,  22904, 22905,  22922, 22923,
	],
	// tournament 79, round 32: matches
	[
		23237, 23238,  23221, 23222,  23223, 23224,  23217, 23218,  23233, 23234,  23209, 23210,  23225, 23226,  23231, 23232,
		23227, 23228,  23211, 23212,  23219, 23220,  23229, 23230,  23207, 23208,  23213, 23214,  23215, 23216,  23235, 23236,
	],
	// tournament 80, round 16: matches
	[
		23494, 23495,  23492, 23493,  23500, 23501,  23502, 23503,  23496, 23497,  23504, 23505,  23490, 23491,  23498, 23499,
	],
	// tournament 83, round 32: matches
	[
		24095, 24096,  24077, 24078,  24089, 24090,  24107, 24108,  24101, 24102,  24085, 24086,  24081, 24082,  24093, 24094,
		24097, 24098,  24091, 24092,  24099, 24100,  24079, 24080,  24087, 24088,  24083, 24084,  24103, 24104,  24105, 24106,
	],
	// tournament 86, round 32: matches
	[
		25158, 25159,  25176, 25177,  25172, 25173,  25160, 25161,  25150, 25151,  25156, 25157,  25178, 25179,  25154, 25155,
		25162, 25163,  25170, 25171,  25174, 25175,  25152, 25153,  25166, 25167,  25148, 25149,  25168, 25169,  25164, 25165,
	],
	// tournament 89, round 8: matches
	[
		26055, 26056,  26053, 26054,  26051, 26052,  26057, 26058,
	],
	// tournament 90, round 32: matches
	[
		26181, 26182,  26169, 26170,  26163, 26164,  26161, 26162,  26159, 26160,  26175, 26176,  26171, 26172,  26157, 26158,
		26155, 26156,  26165, 26166,  26177, 26178,  26173, 26174,  26183, 26184,  26167, 26168,  26185, 26186,  26179, 26180,
	],
	// tournament 91, round 32: matches
	[
		26515, 26516,  26517, 26518,  26513, 26514,  26511, 26512,  26519, 26520,  26523, 26524,  26521, 26522,  26527, 26528,
		26525, 26526,  26531, 26532,  26529, 26530,  26533, 26534,  26503, 26504,  26507, 26508,  26505, 26506,  26509, 26510,
	],
	// tournament 96, round 64: matches
	[
		28189, 28190,  28162, 28161,  28164, 28163,  28194, 28193,  28186, 28185,  28156, 28155,  28154, 28153,  28148, 28147,
		28143, 28144,  28140, 28139,  28160, 28159,  28145, 28146,  28176, 28175,  28191, 28192,  28179, 28180,  28178, 28177,
		28133, 28134,  28142, 28141,  28183, 28184,  28138, 28137,  28152, 28151,  28149, 28150,  28157, 28158,  28170, 28169,
		28196, 28195,  28187, 28188,  28166, 28165,  28182, 28181,  28172, 28171,  28136, 28135,  28168, 28167,  28173, 28174,
	],
	// tournament 97, round 32: matches
	[
		29009, 29010,  28997, 28998,  29005, 29006,  29013, 29014,  29019, 29020,  29017, 29018,  29015, 29016,  29023, 29024,
		28993, 28994,  28995, 28996,  28999, 29000,  29001, 29002,  29003, 29004,  29021, 29022,  29011, 29012,  29007, 29008,
	],
	// tournament 98, round 8: matches
	[
		28889, 28890,  28885, 28886,  28891, 28892,  28887, 28888,
	],
	// tournament 101, round 32: matches
	[
		29548, 29549,  29558, 29559,  29550, 29551,  29556, 29557,  29560, 29561,  29552, 29553,  29564, 29565,  29554, 29555,
		29542, 29543,  29570, 29571,  29546, 29547,  29562, 29563,  29540, 29541,  29544, 29545,  29568, 29569,  29566, 29567,
	],
	// tournament 103, round 32: matches
	[
		29915, 29916,  29929, 29930,  29911, 29912,  29925, 29926,  29905, 29906,  29927, 29928,  29917, 29918,  29903, 29904,
		29907, 29908,  29901, 29902,  29899, 29900,  29921, 29922,  29923, 29924,  29913, 29914,  29919, 29920,  29909, 29910,
	],
	// tournament 106, round 32: matches
	[
		30402, 30403,  30430, 30431,  30432, 30433,  30406, 30407,  30408, 30409,  30404, 30405,  30414, 30415,  30418, 30419,
		30426, 30427,  30410, 30411,  30422, 30423,  30412, 30413,  30420, 30421,  30424, 30425,  30428, 30429,  30416, 30417,
	],
	// tournament 107, round 32: matches
	[
		30882, 30883,  30888, 30889,  30900, 30901,  30886, 30887,  30878, 30879,  30876, 30877,  30892, 30893,  30896, 30897,
		30898, 30899,  30874, 30875,  30884, 30885,  30880, 30881,  30904, 30905,  30894, 30895,  30902, 30903,  30890, 30891,
	],
	// tournament 110, round 32: matches
	[
		31988, 31989,  31980, 31981,  31986, 31987,  31972, 31973,  31982, 31983,  31974, 31975,  31992, 31993,  31977, 31976,
		31966, 31967,  31984, 31985,  31990, 31991,  31978, 31979,  31968, 31969,  31970, 31971,  31962, 31963,  31965, 31964,
	],
	// tournament 113, round 16: matches
	[
		32555, 32556,  32551, 32552,  32553, 32554,  32561, 32562,  32549, 32550,  32547, 32548,  32557, 32558,  32559, 32560,
	],
	// tournament 115, round 16: matches
	[
		33106, 33107,  33100, 33101,  33096, 33097,  33102, 33103,  33092, 33093,  33098, 33099,  33094, 33095,  33104, 33105,
	],
	// tournament 119, round 32: matches
	[
		33932, 33933,  33930, 33931,  33916, 33917,  33906, 33907,  33920, 33921,  33914, 33915,  33910, 33911,  33908, 33909,
		33904, 33905,  33934, 33935,  33922, 33923,  33918, 33919,  33928, 33929,  33926, 33927,  33924, 33925,  33912, 33913,
	],
	// tournament 121, round 32: matches
	[
		34419, 34420,  34421, 34422,  34393, 34394,  34399, 34400,  34397, 34398,  34411, 34412,  34407, 34408,  34409, 34410,
		34391, 34392,  34395, 34396,  34401, 34402,  34413, 34414,  34403, 34404,  34417, 34418,  34415, 34416,  34405, 34406,
	],
	// tournament 125, round 16: matches
	[
		35409, 35410,  35413, 35414,  35405, 35406,  35417, 35418,  35411, 35412,  35407, 35408,  35415, 35416,  35403, 35404,
	],
	// tournament 127, round 32: matches
	[
		35858, 35859,  35866, 35867,  35854, 35855,  35864, 35865,  35862, 35863,  35880, 35881,  35868, 35869,  35856, 35857,
		35872, 35873,  35870, 35871,  35860, 35861,  35850, 35851,  35878, 35879,  35852, 35853,  35874, 35875,  35876, 35877,
	],
	// tournament 128, round 32: matches
	[
		36221, 36222,  36211, 36212,  36219, 36220,  36215, 36216,  36201, 36202,  36207, 36208,  36195, 36196,  36223, 36224,
		36217, 36218,  36213, 36214,  36197, 36198,  36209, 36210,  36205, 36206,  36203, 36204,  36199, 36200,  36225, 36226,
	],
}
.SelectMany(round => round.Select((id, position) => (id, position)))
.ToDictionary(x => x.id, x => x.position);

// Software tournament id => the Roll-Call "Export to CSV" text (Seed,Name).
static readonly Dictionary<int, string> RollCalls = new()
{
	// [123] = """
	// Seed,Name
	// 1,First M. Last
	// """,
};

async Task Main()
{
	(Commit ? "COMMIT" : "DRY RUN - nothing will be written or posted.").Dump("Mode");

	var rows = await GetRowsAsync();
	var tournaments = Tournaments.Where(t => t.LegacyId != null).ToList()
		.ToDictionary(t => t.LegacyId!.Value, t => t.Id);
	var bowlers = Bowlers.Where(b => b.LegacyId != null).ToList()
		.ToDictionary(b => b.LegacyId!.Value, b => b.Id);

	await ReportRulesAsync(rows);

	// The sync saves nothing for a tournament with any round robin row, so it would never show as finished.
	var roundRobin = rows.Where(r => r.Round == RoundRobin).Select(r => r.TournamentId).ToHashSet();
	var toSync = rows.Where(r => r.EndYear >= 2026 && !r.IsTeam && r.Type != Invitational
			&& !roundRobin.Contains(r.TournamentId) && tournaments.ContainsKey(r.TournamentId))
		.Select(r => r.TournamentId).Distinct().Order().ToList();
	toSync.Dump("Tournaments to sync (Software ids)");

	// The website still has matches, but the Software has no rows: a delete call was lost.
	var withRows = rows.Select(r => r.TournamentId).ToHashSet();
	var onWebsite = Matches.Select(m => m.TournamentId).Distinct().ToList().ToHashSet();
	var emptied = tournaments.Where(t => onWebsite.Contains(t.Value) && !withRows.Contains(t.Key))
		.Select(t => t.Key).ToList();
	emptied.Dump("Tournaments to clear (no rows left in the Software)");

	if (Commit && RequestSync)
	{
		await SyncAsync(toSync, emptied, tournaments);
	}

	using var transaction = Commit ? Database.BeginTransaction() : null;

	PortHistory(rows.Where(r => r.EndYear is >= 2019 and <= 2025).ToList(), tournaments, bowlers);
	SetForfeitReason(tournaments);
	var seeds = await PlanSeedsAsync(rows, tournaments);

	if (!Commit)
	{
		return;
	}

	// Clear first, so a swapped seed does not hit the unique index.
	foreach (var (finalist, _) in seeds) finalist.Seed = null;
	await SaveChangesAsync();
	foreach (var (finalist, seed) in seeds) finalist.Seed = seed;
	await SaveChangesAsync();

	transaction!.Commit();
	"Committed".Dump();
}

void PortHistory(List<Row> rows, Dictionary<int, int> tournaments, Dictionary<int, int> bowlers)
{
	rows.Where(r => !tournaments.ContainsKey(r.TournamentId))
		.GroupBy(r => new { r.TournamentId, r.TournamentName })
		.Select(g => new { g.Key.TournamentId, g.Key.TournamentName, Rows = g.Count() })
		.Dump("History: tournaments not on the website (skipped)");
	rows.Where(r => !bowlers.ContainsKey(r.BowlerId))
		.GroupBy(r => r.BowlerId)
		.Select(g => new { SoftwareBowlerId = g.Key, Rows = g.Count() })
		.Dump("History: bowlers not on the website (skipped)");

	rows.Where(r => r.Round == 0).Dump("History: rows with no round (skipped; fix in the Software and run again)");

	var mapped = rows
		.Where(r => r.Round != 0 && tournaments.ContainsKey(r.TournamentId) && bowlers.ContainsKey(r.BowlerId))
		.GroupBy(r => (Tournament: tournaments[r.TournamentId], Bowler: bowlers[r.BowlerId], Round: (short)r.Round))
		.ToList();

	mapped.Where(g => g.Count() > 1).SelectMany(g => g)
		.Dump("History: two Software rows for one key (all skipped; fix and run again)");
	rows.Where(r => r.Score == 1 && r.Winner).Dump("History: a winner with a forfeit score (check)");

	var existing = MatchPlayResults
		.Select(h => new { h.TournamentId, h.BowlerId, h.Round }).ToList()
		.Select(h => (h.TournamentId, h.BowlerId, h.Round))
		.ToHashSet();

	var toInsert = mapped
		.Where(g => g.Count() == 1 && !existing.Contains(g.Key))
		.Select(g => (g.Key, Row: g.Single()))
		.ToList();

	new { Rows = rows.Count, AlreadyLoaded = mapped.Count(g => existing.Contains(g.Key)), ToInsert = toInsert.Count }
		.Dump("History summary");

	if (!Commit)
	{
		return;
	}

	MatchPlayResults.AddRange(toInsert.Select(x =>
	{
		// 1 is a forfeit, 0 is no score: neither is a game bowled.
		var bowled = x.Row.Score > 1;
		return new MatchPlayResults
		{
			TournamentId = x.Key.Tournament,
			BowlerId = x.Key.Bowler,
			Round = x.Key.Round,
			Score = bowled ? x.Row.Score : null,
			Games = bowled && x.Row.Games > 0 ? x.Row.Games : null,
			HighGame = bowled && x.Row.HighGame > 0 ? x.Row.HighGame : null,
			Won = x.Row.Winner,
			Forfeited = x.Row.Score == 1
		};
	}));
}

async Task SyncAsync(List<int> softwareIds, List<int> emptied, Dictionary<int, int> tournaments)
{
	using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
	// Local and production have different keys, saved under separate names.
	var keyName = http.BaseAddress.IsLoopback ? "neba.legacy.apikey.local" : "neba.legacy.apikey";
	http.DefaultRequestHeaders.Add("X-Api-Key", Util.GetPassword(keyName));

	// Match ids change on every sync, so a new id shows that the queued job has finished.
	var lastMatchId = Matches.Select(m => (int?)m.Id).Max() ?? 0;

	// Emptied tournaments are posted but not waited for: they get no new match ids.
	foreach (var id in softwareIds.Concat(emptied))
	{
		using var response = await http.PostAsJsonAsync("legacy/tournaments/match-play/sync", new { tournamentId = id });
		response.EnsureSuccessStatusCode();
	}

	// The route only queues. A tournament that fails a check is retried later and alerts staff.
	List<int> Missing() => softwareIds.Where(id =>
	{
		var websiteId = tournaments[id];
		return !Matches.Any(m => m.TournamentId == websiteId && m.Id > lastMatchId);
	}).ToList();

	for (var attempt = 0; attempt < 24 && Missing().Count > 0; attempt++)
	{
		await Task.Delay(TimeSpan.FromSeconds(5));
	}

	Missing().Dump("Sync: not finished (check alerts, then run again before setting seeds or reasons)");
}

void SetForfeitReason(Dictionary<int, int> tournaments)
{
	var softwareTournament = Util.ReadLine<int?>("Forfeit reason: Software tournament id (empty to skip)");
	if (softwareTournament is null)
	{
		return;
	}

	var forfeitBowler = Util.ReadLine<int>("Software bowler id");
	var roundCode = Util.ReadLine<int>("Software round code");

	// Masters codes are stored as a side (1 winners, -1 losers, 0 final) and a round on that side.
	(int? side, int forfeitRound) = roundCode switch
	{
		105 => (0, 1),
		107 => (-1, 7),
		> 100 => (1, roundCode - 100),
		< 0 => (-1, -roundCode - 100),
		_ => ((int?)null, roundCode),
	};
	var reason = Util.ReadLine("Reason (200 characters at most)")?.Trim();

	if (string.IsNullOrEmpty(reason) || reason.Length > 200)
	{
		"A reason of 1 to 200 characters is needed".Dump("Forfeit reason");
		return;
	}

	if (!tournaments.TryGetValue(softwareTournament.Value, out var tournamentId))
	{
		"That tournament is not on the website".Dump("Forfeit reason");
		return;
	}

	var competitor = (
		from c in MatchCompetitors
		join m in Matches on c.MatchId equals m.Id
		join f in TournamentFinalists on c.FinalistId equals f.DomainId
		join b in Bowlers on f.BowlerId equals b.DomainId
		where m.TournamentId == tournamentId && m.BracketSide == side && m.Round == forfeitRound
			&& b.LegacyId == forfeitBowler
		select c).SingleOrDefault();

	if (competitor is null || !competitor.Forfeited)
	{
		(competitor is null ? "Row not on the website yet" : "Row is not marked forfeited").Dump("Forfeit reason");
		return;
	}

	if (competitor.ForfeitReason is not null)
	{
		competitor.ForfeitReason.Dump("Forfeit reason already set");
		return;
	}

	competitor.ForfeitReason = reason;   // saved only on commit
	reason.Dump("Forfeit reason to set");
}

async Task<List<(TournamentFinalists Finalist, short Seed)>> PlanSeedsAsync(List<Row> rows, Dictionary<int, int> tournaments)
{
	var names = await GetSoftwareNamesAsync();
	var legacyBowlers = Bowlers.Where(b => b.LegacyId != null).ToList()
		.ToDictionary(b => b.DomainId, b => b.LegacyId!.Value);
	var planned = new List<(TournamentFinalists, short)>();

	rows.Where(r => r.EndYear >= 2026 && !r.IsTeam && (r.Type == Masters || r.Format == Eliminator))
		.Select(r => new { r.TournamentId, r.TournamentName }).Distinct()
		.Where(t => !RollCalls.ContainsKey(t.TournamentId))
		.Dump("Seeds: eliminator or Masters with no Roll-Call list");

	foreach (var (softwareId, text) in RollCalls)
	{
		var first = rows.FirstOrDefault(r => r.TournamentId == softwareId);
		if (first is null || (first.Type != Masters && first.Format != Eliminator)
			|| !tournaments.TryGetValue(softwareId, out var tournamentId))
		{
			softwareId.Dump("Seeds: list ignored (unknown, unlinked, or seeds come from the bracket)");
			continue;
		}

		var finalists = TournamentFinalists.Where(f => f.TournamentId == tournamentId).ToList();
		var byName = finalists
			.Where(f => legacyBowlers.ContainsKey(f.BowlerId))
			.ToLookup(f => Normalize(names[legacyBowlers[f.BowlerId]]), StringComparer.OrdinalIgnoreCase);

		var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Where(line => !line.StartsWith("Seed,", StringComparison.OrdinalIgnoreCase))
			.Select(line => line.Split(',', 2))
			.Select(parts => (Seed: short.Parse(parts[0]), Name: Normalize(parts[1])))
			.ToList();

		var matched = lines
			.Where(line => byName[line.Name].Count() == 1)
			.Select(line => (Finalist: byName[line.Name].Single(), line.Seed))
			.ToList();

		var unmatchedLines = lines.Where(line => byName[line.Name].Count() != 1).ToList();
		var unseeded = finalists.Except(matched.Select(m => m.Finalist)).Count();
		var repeated = lines.GroupBy(line => line.Seed).Any(g => g.Count() > 1)
			|| matched.Select(m => m.Finalist).Distinct().Count() != matched.Count;

		if (finalists.Count == 0 || unmatchedLines.Count > 0 || unseeded > 0 || repeated)
		{
			new { softwareId, Finalists = finalists.Count, unmatchedLines, unseeded, repeated }
				.Dump("Seeds: not set for this tournament");
			continue;
		}

		new { softwareId, Count = matched.Count }.Dump("Seeds to set");
		planned.AddRange(matched);
	}

	return planned;
}

static string Normalize(string name)
	=> string.Join(' ', name.Replace(",", "").Split(' ', StringSplitOptions.RemoveEmptyEntries));

async Task ReportRulesAsync(List<Row> rows)
{
	var problems = new List<Problem>();
	var unchecked_ = new List<object>();

	foreach (var group in rows.GroupBy(r => r.TournamentId))
	{
		var first = group.First();

		if (first.IsTeam || first.Type == Invitational || group.Any(r => r.Round == RoundRobin))
		{
			unchecked_.Add(new { first.TournamentId, first.TournamentName, Why = first.IsTeam ? "Team" : "Round robin" });
		}
		else if (first.Type == Masters)
		{
			foreach (var round in group.GroupBy(r => r.Round))
			{
				CheckPairs(round.OrderBy(r => r.Order).ToList(), problems);
			}
		}
		else if (first.Format == Eliminator)
		{
			var top = group.Max(r => r.Round);
			var next = group.Where(r => r.Round < top).Select(r => r.Round).DefaultIfEmpty().Max();

			foreach (var round in group.GroupBy(r => r.Round))
			{
				// A first round with fewer bowlers than its code, or in ShortCutFirstRound, advances enough to fill
				// the next round.
				int? advancing = round.Key == top && (round.Count() < top || ShortCutFirstRound.Contains(first.TournamentId))
					? next : null;
				CheckEliminator(round.ToList(), advancing, problems);
			}
		}
		else if (EliminatorFirstRound.Contains(first.TournamentId))
		{
			var top = group.Max(r => r.Round);
			var bracket = group.Where(r => r.Round < top).ToList();
			var firstBracketRound = bracket.Max(r => r.Round);
			var eliminator = group.Where(r => r.Round == top).ToList();

			// The winners may fill only part of that round, joining bowlers who skipped the eliminator.
			var advanced = bracket.Where(r => r.Round == firstBracketRound).Select(r => r.BowlerId)
				.Intersect(eliminator.Select(r => r.BowlerId)).Count();
			CheckEliminator(eliminator, advanced, problems);
			foreach (var lost in eliminator.Where(r => r.Winner).Select(r => r.BowlerId)
				.Except(bracket.Where(r => r.Round == firstBracketRound).Select(r => r.BowlerId)))
			{
				problems.Add(Problem.For(eliminator[0], "Winner of the round before is missing", lost));
			}
			CheckBracket(bracket, problems);
		}
		else
		{
			CheckBracket(group.ToList(), problems);
		}
	}

	var bowlerTable = await QuerySoftwareDatabaseAsync("select Id, FirstName, LastName from dbo.Bowlers");
	var bowlerNames = bowlerTable.AsEnumerable().ToDictionary(
		r => r.Field<int>("Id"),
		r => new { Id = r.Field<int>("Id"), FirstName = r.Field<string>("FirstName"), LastName = r.Field<string>("LastName") });

	problems.OrderBy(p => p.TournamentId).ThenByDescending(p => p.Round)
		.Select(p => new
		{
			p.TournamentId, p.TournamentName, p.Start, p.End, p.Round, p.What,
			Bowlers = p.BowlerIds.Select(id => bowlerNames[id]).ToList()
		})
		.Dump("Rounds that break the rules", 2);
	unchecked_.Dump("Not checked", 1);
}

// Consecutive ids make a match. Returns the winners in match order.
static List<int> CheckPairs(List<Row> ordered, List<Problem> problems)
{
	var winners = new List<int>();

	foreach (var pair in ordered.Chunk(2))
	{
		var problem = MatchProblem(pair);
		if (problem is null)
		{
			winners.Add(pair.Single(r => r.Winner).BowlerId);
		}
		else
		{
			problems.Add(Problem.For(pair[0], problem, [.. pair.Select(r => r.BowlerId)]));
		}
	}

	return winners;
}

static string? MatchProblem(IReadOnlyCollection<Row> pair)
{
	if (pair.Count != 2) return "Not two bowlers";
	if (pair.Count(r => r.Winner) != 1) return "Not one winner and one loser";

	var won = pair.Single(r => r.Winner);
	var lost = pair.Single(r => !r.Winner);
	if (won.Score == 1) return "Winner has a forfeit score";

	// A tie is a roll-off. A forfeit (1) is below any score.
	return won.Score < lost.Score ? "Winner scored less" : null;
}

static void CheckBracket(List<Row> rows, List<Problem> problems)
{
	var byRound = rows.GroupBy(r => r.Round).ToDictionary(g => g.Key, g => g.OrderBy(r => r.Order).ToList());
	var top = byRound.Keys.Max();
	if (top < 2)
	{
		problems.Add(Problem.For(rows[0], "Unexpected round code"));
		return;
	}

	var full = 1 << (int)Math.Log2(top);

	var expected = new List<int> { top };
	for (var r = full == top ? top / 2 : full; r >= 2; r /= 2) expected.Add(r);

	foreach (var code in byRound.Keys.Except(expected))
	{
		problems.Add(Problem.For(byRound[code][0], "Unexpected round code"));
	}

	List<int> winners = [];
	foreach (var code in expected)
	{
		if (!byRound.TryGetValue(code, out var round))
		{
			if (byRound.Keys.Any(k => k < code))
			{
				problems.Add(Problem.For(rows[0], "Round is missing") with { Round = code });
			}
			return;
		}

		var before = problems.Count;

		// The round of 40 was once 24 bowlers in groups of three. Later it was 16, head to head.
		if (code == 40 && round.Count > 16)
		{
			winners = CheckTrios(round, problems);
		}
		else if (code == top || code == full || PairedById.Contains(rows[0].TournamentId))
		{
			// The first round, the first full round after play-ins, and PairedById tournaments go by id.
			var previousWinners = winners;
			winners = CheckPairs(round, problems);
			foreach (var lost in previousWinners.Except(round.Select(r => r.BowlerId)))
			{
				problems.Add(Problem.For(round[0], "Winner of the round before is missing", lost));
			}
			if (code != top && code != full && round.Count != previousWinners.Count)
			{
				problems.Add(Problem.For(round[0], "Row count does not fit the round before"));
			}
		}
		else
		{
			// Later rounds ignore ids: winners of matches 1 and 2 meet, then 3 and 4.
			var next = new List<int>();
			foreach (var meeting in winners.Chunk(2))
			{
				var pair = round.Where(r => meeting.Contains(r.BowlerId)).ToList();
				var problem = MatchProblem(pair);
				if (problem is null) next.Add(pair.Single(r => r.Winner).BowlerId);
				else problems.Add(Problem.For(round[0], problem, meeting));
			}
			if (round.Count != winners.Count) problems.Add(Problem.For(round[0], "Row count does not fit the round before"));
			winners = next;
		}

		if (problems.Count > before) return;   // later rounds cannot be worked out
	}
}

// Consecutive rows make a group of three. The top two scores win. Returns the winners in group order.
static List<int> CheckTrios(List<Row> ordered, List<Problem> problems)
{
	var winners = new List<int>();

	foreach (var trio in ordered.Chunk(3))
	{
		var problem = TrioProblem(trio);
		if (problem is null)
		{
			winners.AddRange(trio.Where(r => r.Winner).Select(r => r.BowlerId));
		}
		else
		{
			problems.Add(Problem.For(trio[0], problem, [.. trio.Select(r => r.BowlerId)]));
		}
	}

	return winners;
}

static string? TrioProblem(IReadOnlyCollection<Row> trio)
{
	if (trio.Count != 3) return "Not three bowlers";
	if (trio.Count(r => r.Winner) != 2) return "Not two winners and one loser";
	if (trio.Any(r => r.Winner && r.Score == 1)) return "Winner has a forfeit score";

	// A tie for second is a roll-off.
	var lowestWinner = trio.Where(r => r.Winner).Min(r => r.Score);
	return trio.Single(r => !r.Winner).Score > lowestWinner ? "Loser outscored a winner" : null;
}

// No order check: half win (or `advancing`, for a short first round), and no loser outscores the lowest winner.
static void CheckEliminator(List<Row> round, int? advancing, List<Problem> problems)
{
	var won = round.Where(r => r.Winner).ToList();
	var lost = round.Where(r => !r.Winner).ToList();

	if (won.Count != lost.Count && won.Count != advancing)
	{
		problems.Add(Problem.For(round[0], $"{won.Count} winners, {lost.Count} losers"));
	}
	else if (won.Any(r => r.Score == 1))
	{
		problems.Add(Problem.For(round[0], "A winner has a forfeit score"));
	}
	else if (round.Any(r => r.Score > 1) && lost.Max(r => r.Score) > won.Min(r => r.Score))
	{
		problems.Add(Problem.For(round[0], "A loser outscored a winner"));
	}
}

record Row(
	int Id, int TournamentId, string TournamentName, int EndYear, int? Type, int? Format, bool IsTeam,
	int BowlerId, int Round, int Score, int Games, int HighGame, bool Winner, DateOnly Start, DateOnly End)
{
	public double Order => BracketOrder.TryGetValue(Id, out var position) ? position
		: EnteredLate.TryGetValue(Id, out var after) ? after + 0.5 : Id;
}

record Problem(int TournamentId, string TournamentName, DateOnly Start, DateOnly End, int Round, string What, int[] BowlerIds)
{
	public static Problem For(Row row, string what, params int[] bowlerIds) =>
		new(row.TournamentId, row.TournamentName, row.Start, row.End, row.Round, what, bowlerIds);
}

async Task<List<Row>> GetRowsAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select s.Id, s.TournamentId, t.Name, year(t.[End]) as EndYear, st.TournamentType, st.FinalsFormat,
			cast(case when tt.Id is null then 0 else 1 end as bit) as IsTeam,
			s.BowlerId, m.Round, m.Score, m.Games, m.HighGame, m.Winner, t.[Start], t.[End]
		from dbo.Stats s
		join dbo.Stats_MatchPlayStats m on m.Id = s.Id
		join dbo.Tournaments t on t.Id = s.TournamentId
		left join dbo.Tournaments_SinglesTournament st on st.Id = t.Id
		left join dbo.Tournaments_TeamTournament tt on tt.Id = t.Id
		where t.[End] >= '20190101'
		order by s.Id
		""");

	return [.. table.AsEnumerable().Select(r => new Row(
		r.Field<int>("Id"), r.Field<int>("TournamentId"), r.Field<string>("Name")!, r.Field<int>("EndYear"),
		r.Field<int?>("TournamentType"), r.Field<int?>("FinalsFormat"), r.Field<bool>("IsTeam"),
		r.Field<int>("BowlerId"), r.Field<int>("Round"), r.Field<int>("Score"), r.Field<int>("Games"),
		r.Field<int>("HighGame"), r.Field<bool>("Winner"),
		DateOnly.FromDateTime(r.Field<DateTime>("Start")), DateOnly.FromDateTime(r.Field<DateTime>("End"))))];
}

// As the Software's Bowler.GetName, with the commas its CSV export removes.
async Task<Dictionary<int, string>> GetSoftwareNamesAsync()
{
	var table = await QuerySoftwareDatabaseAsync("select Id, FirstName, MiddleInitial, LastName, Suffix from dbo.Bowlers");

	return table.AsEnumerable().ToDictionary(
		r => r.Field<int>("Id"),
		r =>
		{
			var middle = r.Field<string>("MiddleInitial")?.Trim();
			return $"{r.Field<string>("FirstName")} {(string.IsNullOrEmpty(middle) ? "" : middle + ".")} "
				+ $"{r.Field<string>("LastName")} {r.Field<string>("Suffix")}";
		});
}

#region Database Queries

public async Task<DataTable> QuerySoftwareDatabaseAsync(string query)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new(query, connection);
	DataTable table = new();
	await Task.Run(() => new SqlDataAdapter(command).Fill(table));
	return table;
}

#endregion
