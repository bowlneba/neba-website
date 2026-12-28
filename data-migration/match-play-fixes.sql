-- Match play corrections for the Software database. Ids only: this repository is public.
-- Run one block at a time. Each commits only if exactly 1 row changed, so running it again changes nothing.
-- The user runs each block when it is delivered, so record new ones as "run <date>".


-- Tournament 5, round 16, Stats 1741: recorded under bowler 1642, bowled by bowler 4036.
-- Status: run 2026-12-28
-- Affected bowlers: 1642, 4036
begin transaction;

update s
set s.BowlerId = 4036
from dbo.Stats s
join dbo.Stats_MatchPlayStats m on m.Id = s.Id
where s.Id = 1741
	and s.TournamentId = 5
	and s.BowlerId = 1642
	and m.Round = 16
	and m.Score = 223;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 6, round 8, Stats 2913: marked as winner, lost 223-224.
-- Status: run 2026-12-28
-- Affected bowlers: 1770
begin transaction;

update m
set m.Winner = 0
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 2913
	and s.TournamentId = 6
	and s.BowlerId = 1770
	and m.Round = 8
	and m.Score = 223
	and m.Winner = 1;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 12, round 16, Stats 4332: marked as loser, won 300-193.
-- Status: run 2026-12-28
-- Affected bowlers: 3032
begin transaction;

update m
set m.Winner = 1
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 4332
	and s.TournamentId = 12
	and s.BowlerId = 3032
	and m.Round = 16
	and m.Score = 300
	and m.Winner = 0;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 12, round 16, Stats 4335: recorded under bowler 3601, bowled by bowler 284.
-- Status: run 2026-12-28
-- Affected bowlers: 3601, 284
begin transaction;

update s
set s.BowlerId = 284
from dbo.Stats s
join dbo.Stats_MatchPlayStats m on m.Id = s.Id
where s.Id = 4335
	and s.TournamentId = 12
	and s.BowlerId = 3601
	and m.Round = 16
	and m.Score = 166;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 21, round 32, Stats 6843: score recorded as 112, bowled 223.
-- Status: run 2026-12-28
-- Affected bowlers: 1810
begin transaction;

update m
set m.Score = 223,
	m.HighGame = 223
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 6843
	and s.TournamentId = 21
	and s.BowlerId = 1810
	and m.Round = 32
	and m.Score = 112
	and m.HighGame = 112;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 21, round 16, Stats 6874: score recorded as 177, bowled 288.
-- Status: run 2026-12-28
-- Affected bowlers: 3405
begin transaction;

update m
set m.Score = 288,
	m.HighGame = 288
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 6874
	and s.TournamentId = 21
	and s.BowlerId = 3405
	and m.Round = 16
	and m.Score = 177
	and m.HighGame = 177;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 21, round 16, Stats 6876: marked as winner, lost 256-269.
-- Status: run 2026-12-28
-- Affected bowlers: 3345
begin transaction;

update m
set m.Winner = 0
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 6876
	and s.TournamentId = 21
	and s.BowlerId = 3345
	and m.Round = 16
	and m.Score = 256
	and m.Winner = 1;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 22, round 2, Stats 7152: marked as winner, lost 245-249.
-- Status: run 2026-12-28
-- Affected bowlers: 2552
begin transaction;

update m
set m.Winner = 0
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 7152
	and s.TournamentId = 22
	and s.BowlerId = 2552
	and m.Round = 2
	and m.Score = 245
	and m.Winner = 1;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 23, round 32, Stats 7467: score recorded as 245, bowled 210.
-- Status: run 2026-12-28
-- Affected bowlers: 553
begin transaction;

update m
set m.Score = 210,
	m.HighGame = 210
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 7467
	and s.TournamentId = 23
	and s.BowlerId = 553
	and m.Round = 32
	and m.Score = 245
	and m.HighGame = 245;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 26, round 16, Stats 8264: score recorded as 201, bowled 207.
-- Status: run 2026-12-28
-- Affected bowlers: 2903
begin transaction;

update m
set m.Score = 207,
	m.HighGame = 207
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 8264
	and s.TournamentId = 26
	and s.BowlerId = 2903
	and m.Round = 16
	and m.Score = 201
	and m.HighGame = 201;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 36, round 32, Stats 11364: marked as loser, won 236-235.
-- Status: run 2026-12-28
-- Affected bowlers: 4122
begin transaction;

update m
set m.Winner = 1
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 11364
	and s.TournamentId = 36
	and s.BowlerId = 4122
	and m.Round = 32
	and m.Score = 236
	and m.Winner = 0;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 37, round 16, Stats 11845: marked as winner, lost 236-290.
-- Status: run 2026-12-28
-- Affected bowlers: 196
begin transaction;

update m
set m.Winner = 0
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 11845
	and s.TournamentId = 37
	and s.BowlerId = 196
	and m.Round = 16
	and m.Score = 236
	and m.Winner = 1;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 39, round 4, Stats 12768: score recorded as 238, bowled 237.
-- Status: run 2026-12-28
-- Affected bowlers: 737
begin transaction;

update m
set m.Score = 237,
	m.HighGame = 237
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 12768
	and s.TournamentId = 39
	and s.BowlerId = 737
	and m.Round = 4
	and m.Score = 238
	and m.HighGame = 238;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 42, round 48, Stats 13630: score recorded as 172, bowled 173.
-- Status: run 2026-12-28
-- Affected bowlers: 3720
begin transaction;

update m
set m.Score = 173,
	m.HighGame = 173
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 13630
	and s.TournamentId = 42
	and s.BowlerId = 3720
	and m.Round = 48
	and m.Score = 172
	and m.HighGame = 172;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 42, round 48, Stats 13645: score recorded as 143, bowled 145.
-- Status: run 2026-12-28
-- Affected bowlers: 2000
begin transaction;

update m
set m.Score = 145,
	m.HighGame = 145
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 13645
	and s.TournamentId = 42
	and s.BowlerId = 2000
	and m.Round = 48
	and m.Score = 143
	and m.HighGame = 143;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 47, round 102, Stats 14747: marked as winner, lost 176-224.
-- Status: run 2026-12-28
-- Affected bowlers: 1739
begin transaction;

update m
set m.Winner = 0
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 14747
	and s.TournamentId = 47
	and s.BowlerId = 1739
	and m.Round = 102
	and m.Score = 176
	and m.Winner = 1;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 51, round 16, Stats 15740: recorded under bowler 2758, bowled by bowler 498.
-- Status: run 2026-12-28
-- Affected bowlers: 2758, 498
begin transaction;

update s
set s.BowlerId = 498
from dbo.Stats s
join dbo.Stats_MatchPlayStats m on m.Id = s.Id
where s.Id = 15740
    and s.TournamentId = 51
    and s.BowlerId = 2758
    and m.Round = 16
    and m.Score = 237;

if @@rowcount = 1
    commit;
else
    rollback;
go


-- Tournament 65, round 48, Stats 19690: score recorded as 226, bowled 216.
-- Status: run 2026-12-28
-- Affected bowlers: 4067
begin transaction;

update m
set m.Score = 216,
	m.HighGame = 216
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 19690
	and s.TournamentId = 65
	and s.BowlerId = 4067
	and m.Round = 48
	and m.Score = 226
	and m.HighGame = 226;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 65, round 48, Stats 19709: recorded under bowler 2000, bowled by bowler 3509.
-- Status: run 2026-12-28
-- Affected bowlers: 2000, 3509
begin transaction;

update s
set s.BowlerId = 3509
from dbo.Stats s
join dbo.Stats_MatchPlayStats m on m.Id = s.Id
where s.Id = 19709
	and s.TournamentId = 65
	and s.BowlerId = 2000
	and m.Round = 48
	and m.Score = 165;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 65, round 16, Stats 19754: marked as loser, won 246-176.
-- Status: run 2026-12-28
-- Affected bowlers: 3030
begin transaction;

update m
set m.Winner = 1
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 19754
	and s.TournamentId = 65
	and s.BowlerId = 3030
	and m.Round = 16
	and m.Score = 246
	and m.Winner = 0;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 68, round 16, Stats 20827: score recorded as 215, bowled 217.
-- Status: run 2026-12-28
-- Affected bowlers: 2578
begin transaction;

update m
set m.Score = 217,
	m.HighGame = 217
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 20827
	and s.TournamentId = 68
	and s.BowlerId = 2578
	and m.Round = 16
	and m.Score = 215
	and m.HighGame = 215;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 71, Stats 21856-21859: play-ins recorded as round 8, should be round 6.
-- Commits only if all 4 rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 4511, 2783, 4395, 4462
begin transaction;

update m
set m.Round = 6
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 71
	and m.Round = 8
	and ((m.Id = 21856 and s.BowlerId = 4511)
		or (m.Id = 21857 and s.BowlerId = 2783)
		or (m.Id = 21858 and s.BowlerId = 4395)
		or (m.Id = 21859 and s.BowlerId = 4462));

if @@rowcount = 4
	commit;
else
	rollback;
go


-- Tournament 75, round 32, Stats 22406: recorded under bowler 3601, bowled by bowler 1739.
-- Status: run 2026-12-28
-- Affected bowlers: 3601, 1739
begin transaction;

update s
set s.BowlerId = 1739
from dbo.Stats s
join dbo.Stats_MatchPlayStats m on m.Id = s.Id
where s.Id = 22406
	and s.TournamentId = 75
	and s.BowlerId = 3601
	and m.Round = 32
	and m.Score = 223;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 75, round 32, Stats 22393: score recorded as 178, bowled 175.
-- Status: run 2026-12-28
-- Affected bowlers: 3032
begin transaction;

update m
set m.Score = 175,
	m.HighGame = 175
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 22393
	and s.TournamentId = 75
	and s.BowlerId = 3032
	and m.Round = 32
	and m.Score = 178
	and m.HighGame = 178;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 75, round 2, Stats 22439: score recorded as 160, bowled 162.
-- Status: run 2026-12-28
-- Affected bowlers: 2453
begin transaction;

update m
set m.Score = 162,
	m.HighGame = 162
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 22439
	and s.TournamentId = 75
	and s.BowlerId = 2453
	and m.Round = 2
	and m.Score = 160
	and m.HighGame = 160;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 76, Stats 22719-22722: play-ins recorded as round 8, should be round 6.
-- Commits only if all 4 rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 4395, 4038, 4391, 4584
begin transaction;

update m
set m.Round = 6
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 76
	and m.Round = 8
	and ((m.Id = 22719 and s.BowlerId = 4395)
		or (m.Id = 22720 and s.BowlerId = 4038)
		or (m.Id = 22721 and s.BowlerId = 4391)
		or (m.Id = 22722 and s.BowlerId = 4584));

if @@rowcount = 4
	commit;
else
	rollback;
go


-- Tournament 78, round 16, Stats 22944: score recorded as 177, bowled 147.
-- Status: run 2026-12-28
-- Affected bowlers: 4138
begin transaction;

update m
set m.Score = 147,
	m.HighGame = 147
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 22944
	and s.TournamentId = 78
	and s.BowlerId = 4138
	and m.Round = 16
	and m.Score = 177
	and m.HighGame = 177;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 78, round 16, Stats 22935: score recorded as 192, bowled 152.
-- Status: run 2026-12-28
-- Affected bowlers: 3405
begin transaction;

update m
set m.Score = 152,
	m.HighGame = 152
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 22935
	and s.TournamentId = 78
	and s.BowlerId = 3405
	and m.Round = 16
	and m.Score = 192
	and m.HighGame = 192;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 79, round 32, Stats 23232: recorded under bowler 2000, bowled by bowler 3509.
-- Status: run 2026-12-28
-- Affected bowlers: 2000, 3509
begin transaction;

update s
set s.BowlerId = 3509
from dbo.Stats s
join dbo.Stats_MatchPlayStats m on m.Id = s.Id
where s.Id = 23232
	and s.TournamentId = 79
	and s.BowlerId = 2000
	and m.Round = 32
	and m.Score = 204;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 83, round 32, Stats 24097: score recorded as 189, bowled 184.
-- Status: run 2026-12-28
-- Affected bowlers: 31
begin transaction;

update m
set m.Score = 184,
	m.HighGame = 184
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 24097
	and s.TournamentId = 83
	and s.BowlerId = 31
	and m.Round = 32
	and m.Score = 189
	and m.HighGame = 189;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 90, round 8, Stats 26203 and 26204: winner flags swapped, 26203 won 239-234.
-- Commits only if both rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 3925, 2975
begin transaction;

update m
set m.Winner = case when m.Id = 26203 then 1 else 0 end
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 90
	and m.Round = 8
	and ((m.Id = 26203 and s.BowlerId = 3925 and m.Score = 239 and m.Winner = 0)
		or (m.Id = 26204 and s.BowlerId = 2975 and m.Score = 234 and m.Winner = 1));

if @@rowcount = 2
	commit;
else
	rollback;
go


-- Tournament 91, round 32, Stats 26533: score recorded as 248, bowled 245.
-- Status: run 2026-12-28
-- Affected bowlers: 1073
begin transaction;

update m
set m.Score = 245,
	m.HighGame = 245
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 26533
	and s.TournamentId = 91
	and s.BowlerId = 1073
	and m.Round = 32
	and m.Score = 248
	and m.HighGame = 248;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 95, round 32, Stats 27857: score recorded as 193, bowled 268.
-- Status: run 2026-12-28
-- Affected bowlers: 4234
begin transaction;

update m
set m.Score = 268,
	m.HighGame = 268
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 27857
	and s.TournamentId = 95
	and s.BowlerId = 4234
	and m.Round = 32
	and m.Score = 193
	and m.HighGame = 193;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 97, round 8, Stats 29043: won 225-200, recorded as a loss.
-- Status: run 2026-12-28
-- Affected bowlers: 1236
begin transaction;

update m
set m.Winner = 1
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 29043
	and s.TournamentId = 97
	and s.BowlerId = 1236
	and m.Round = 8
	and m.Score = 225
	and m.Winner = 0;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 101, round 32, Stats 29554: bowled 237, recorded as 235.
-- Status: run 2026-12-28
-- Affected bowlers: 2615
begin transaction;

update m
set m.Score = 237, m.HighGame = 237
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 29554
	and s.TournamentId = 101
	and s.BowlerId = 2615
	and m.Round = 32
	and m.Score = 235
	and m.Games = 1
	and m.HighGame = 235;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 110, round 32, Stats 31970 and 31971: tied 215-215, recorded with the roll-off (40, 50) added.
-- Winner flags are correct. Commits only if both rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 553, 278
begin transaction;

update m
set m.Score = 215,
	m.HighGame = 215
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 110
	and m.Round = 32
	and m.Games = 1
	and ((m.Id = 31970 and s.BowlerId = 553 and m.Score = 255 and m.HighGame = 255)
		or (m.Id = 31971 and s.BowlerId = 278 and m.Score = 265 and m.HighGame = 265));

if @@rowcount = 2
	commit;
else
	rollback;
go


-- Tournament 112, Stats 32439-32442: play-ins recorded as round 8, should be round 6.
-- Commits only if all 4 rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 573, 2394, 3858, 3512
begin transaction;

update m
set m.Round = 6
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 112
	and m.Round = 8
	and ((m.Id = 32439 and s.BowlerId = 573)
		or (m.Id = 32440 and s.BowlerId = 2394)
		or (m.Id = 32441 and s.BowlerId = 3858)
		or (m.Id = 32442 and s.BowlerId = 3512));

if @@rowcount = 4
	commit;
else
	rollback;
go


-- Tournament 119, round 32, Stats 33906 and 33907: tied 212-212 on the bracket, recorded as 268 and 236.
-- Winner flags are correct. Commits only if both rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 4372, 1548
begin transaction;

update m
set m.Score = 212,
	m.HighGame = 212
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 119
	and m.Round = 32
	and m.Games = 1
	and ((m.Id = 33906 and s.BowlerId = 4372 and m.Score = 268 and m.HighGame = 268)
		or (m.Id = 33907 and s.BowlerId = 1548 and m.Score = 236 and m.HighGame = 236));

if @@rowcount = 2
	commit;
else
	rollback;
go


-- Tournament 121, round 32, Stats 34409: recorded as 192, the bracket shows 191. Winner flag is correct.
-- Status: run 2026-12-28
-- Affected bowlers: 1944
begin transaction;

update m
set m.Score = 191,
	m.HighGame = 191
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 34409
	and s.TournamentId = 121
	and s.BowlerId = 1944
	and m.Round = 32
	and m.Games = 1
	and m.Score = 192
	and m.HighGame = 192;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 127, round 32, Stats 35864: recorded as 189, the bracket shows 188. Winner flag is correct.
-- Status: run 2026-12-28
-- Affected bowlers: 3345
begin transaction;

update m
set m.Score = 188,
	m.HighGame = 188
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 35864
	and s.TournamentId = 127
	and s.BowlerId = 3345
	and m.Round = 32
	and m.Games = 1
	and m.Score = 189
	and m.HighGame = 189;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 134, round 8, Stats 37916 and 37917: scores and winner flags swapped, 37916 won 279-194.
-- Commits only if both rows changed.
-- Status: run 2026-12-28
-- Affected bowlers: 4209, 4252
begin transaction;

update m
set m.Score = case when m.Id = 37916 then 279 else 194 end,
	m.HighGame = case when m.Id = 37916 then 279 else 194 end,
	m.Winner = case when m.Id = 37916 then 1 else 0 end
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where s.TournamentId = 134
	and m.Round = 8
	and m.Games = 1
	and ((m.Id = 37916 and s.BowlerId = 4209 and m.Score = 194 and m.HighGame = 194 and m.Winner = 0)
		or (m.Id = 37917 and s.BowlerId = 4252 and m.Score = 279 and m.HighGame = 279 and m.Winner = 1));

if @@rowcount = 2
	commit;
else
	rollback;
go


-- Tournament 134, round 16, Stats 37901: recorded as 237, the bracket shows 227. Winner flag is correct.
-- Status: run 2026-12-28
-- Affected bowlers: 4209
begin transaction;

update m
set m.Score = 227,
	m.HighGame = 227
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 37901
	and s.TournamentId = 134
	and s.BowlerId = 4209
	and m.Round = 16
	and m.Games = 1
	and m.Score = 237
	and m.HighGame = 237;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 134, round 4, Stats 37925: recorded as 227, the bracket shows 200. Winner flag is correct.
-- Status: run 2026-12-28
-- Affected bowlers: 2453
begin transaction;

update m
set m.Score = 200,
	m.HighGame = 200
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 37925
	and s.TournamentId = 134
	and s.BowlerId = 2453
	and m.Round = 4
	and m.Games = 1
	and m.Score = 227
	and m.HighGame = 227;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 167, round 32, Stats 47361: recorded as 234, the bracket shows 235. Winner flag is correct.
-- Status: run 2026-12-28
-- Affected bowlers: 4295
begin transaction;

update m
set m.Score = 235,
	m.HighGame = 235
from dbo.Stats_MatchPlayStats m
join dbo.Stats s on s.Id = m.Id
where m.Id = 47361
	and s.TournamentId = 167
	and s.BowlerId = 4295
	and m.Round = 32
	and m.Games = 1
	and m.Score = 234
	and m.HighGame = 234;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 167, round 16: row missing for bowler 2098, lost with 194.
-- Status: run 2026-12-28
-- Affected bowlers: 2098
set xact_abort on;
begin transaction;

insert into dbo.Stats (BowlerId, TournamentId, Audit_CreatedTimestamp, Audit_UpdatedTimestamp,
	Audit_CreatedUserName, Audit_UpdatedUserName)
select 2098, 167, getdate(), getdate(), N'match-play-fixes', N'match-play-fixes'
where not exists (select 1 from dbo.Stats s join dbo.Stats_MatchPlayStats m on m.Id = s.Id
	where s.TournamentId = 167 and s.BowlerId = 2098 and m.Round = 16);

insert into dbo.Stats_MatchPlayStats (Id, Round, Score, Games, HighGame, Winner)
select scope_identity(), 16, 194, 1, 194, 0
where scope_identity() is not null;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 167, round 16: row missing for bowler 2203, won with 207.
-- Status: run 2026-12-28
-- Affected bowlers: 2203
set xact_abort on;
begin transaction;

insert into dbo.Stats (BowlerId, TournamentId, Audit_CreatedTimestamp, Audit_UpdatedTimestamp,
	Audit_CreatedUserName, Audit_UpdatedUserName)
select 2203, 167, getdate(), getdate(), N'match-play-fixes', N'match-play-fixes'
where not exists (select 1 from dbo.Stats s join dbo.Stats_MatchPlayStats m on m.Id = s.Id
	where s.TournamentId = 167 and s.BowlerId = 2203 and m.Round = 16);

insert into dbo.Stats_MatchPlayStats (Id, Round, Score, Games, HighGame, Winner)
select scope_identity(), 16, 207, 1, 207, 1
where scope_identity() is not null;

if @@rowcount = 1
	commit;
else
	rollback;
go


-- Tournament 167, round 16: row missing for bowler 4703, lost with 233.
-- Status: run 2026-12-28
-- Affected bowlers: 4703
set xact_abort on;
begin transaction;

insert into dbo.Stats (BowlerId, TournamentId, Audit_CreatedTimestamp, Audit_UpdatedTimestamp,
	Audit_CreatedUserName, Audit_UpdatedUserName)
select 4703, 167, getdate(), getdate(), N'match-play-fixes', N'match-play-fixes'
where not exists (select 1 from dbo.Stats s join dbo.Stats_MatchPlayStats m on m.Id = s.Id
	where s.TournamentId = 167 and s.BowlerId = 4703 and m.Round = 16);

insert into dbo.Stats_MatchPlayStats (Id, Round, Score, Games, HighGame, Winner)
select scope_identity(), 16, 233, 1, 233, 0
where scope_identity() is not null;

if @@rowcount = 1
	commit;
else
	rollback;
go
