namespace PaintTheTownRedAccess;

/// <summary>
/// Every piece of wording the mod speaks on its own behalf, in English. Game text is read
/// as the game shows it.
/// </summary>
internal static class Strings
{
    public const string Loaded = "Paint the Town Red Access loaded";
    public const string UiDumpWritten = "Screen dump written";
    public const string InputDumpWritten = "Input dump written";

    public const string Position = "{0} of {1}";
    public const string RoleSelector = "selector";
    public const string RoleSlider = "slider";
    public const string RoleDropdown = "dropdown";
    public const string RoleEdit = "edit";
    public const string RoleScrollbar = "scrollbar";
    public const string Checked = "checked";
    public const string NotChecked = "not checked";
    public const string Tab = "{0} tab, {1}";
    public const string Loading = "loading {0}";
    public const string By = "{0}, by {1}";
    public const string Cost = "cost {0}";
    public const string Owned = "owned {0}";
    public const string Unavailable = "unavailable";
    public const string Paused = "paused";
    public const string NoTabs = "no tabs here";

    // Directions relative to where the player faces, by Spatial.Sector.
    public static readonly string[] Directions =
        { "ahead", "ahead right", "right", "behind right", "behind", "behind left", "left", "ahead left" };
    public const string Close = "close";
    public const string Metre = "{0} metre";
    public const string Metres = "{0} metres";
    public const string Above = "above";
    public const string Below = "below";

    public const string Health = "health {0}";
    public const string NotInGame = "not in a level";

    // Scanner (Stardew Access / Setsuna layout).
    public const string CatAll = "everything";
    public const string CatEnemies = "enemies";
    public const string CatWeapons = "weapons";
    public const string CatItems = "items";
    public const string CatExits = "exits and doors";
    public const string CatButtons = "buttons";
    public const string CatPlaces = "places";
    public const string Button = "button";
    public const string On = "on";
    public const string Off = "off";
    public const string Pressed = "pressed {0}";
    public const string NoButtons = "no buttons here";
    public const string ButtonMenuOpen = "buttons menu.";
    public const string MenuClosed = "closed";
    public const string ButtonTab = "{0}, {1} buttons.";
    public const string TabEnemies = "enemies";
    public const string TabWeapons = "weapons";
    public const string TabBattle = "battle simulator";
    public const string NoEnemies = "no enemies";
    public const string TabPlayer = "player";
    public const string TabOther = "other";
    public const string CategoryCount = "{0}, {1}";
    public const string Count0 = "none";
    public const string Count1 = "1 thing";
    public const string CountN = "{0} things";
    public const string NothingNearby = "no {0} nearby";
    public const string ScanItem = "{0}, {1} of {2}";
    public const string Gone = "{0} is gone";
    public const string BeaconOn = "beacon on";
    public const string BeaconOff = "beacon off";
    public const string WalkingTo = "walking to {0}, {1}";
    public const string WalkOff = "walk stopped";
    public const string WalkWater = "walk stopped, water ahead";
    public const string WalkDrop = "walk stopped, drop ahead";
    public const string WalkStuck = "stuck, can't get to {0}, {1} away";
    public const string Arrived = "arrived at {0}";
    public const string Angry = "angry";
    public const string Neutral = "neutral";
    public const string Friendly = "friendly";
    public const string Down = "down";
    public const string PickedUp = "picked up {0}";
    public const string NothingInReach = "nothing in reach";
    public const string Exit = "exit";
    public const string Person = "person";
    public const string WhoDisco = "disco goer";
    public const string WhoBouncer = "bouncer";
    public const string WhoBikerBoss = "biker boss";
    public const string WhoBigPrisoner = "big prisoner";
    public const string WhoMusclePrisoner = "muscle prisoner";
    public const string WhoTricksterBigPrisoner = "trickster big prisoner";
    public const string WhoBlackbeardBouncer = "Blackbeard's bouncer";
    public const string WhoTheEndBoss = "the final boss";
    public const string WhoAmigo = "amigo";
    public const string WhoBartender = "bartender";
    public const string WhoBig = "big {0}";
    public const string WhoMuscle = "muscle {0}";
    public const string WhoPegLeg = "{0} with a peg leg";
    public const string WhoHookHand = "{0} with a hook hand";
    public const string Wielding = "{0} wielding {1}";
    public const string WithShield = "{0} with {1}";
    public const string WieldingAndShield = "{0} wielding {1} and {2}";
    public const string ExitDoor = "exit door";
    public const string Door = "door";
    public const string EnemiesLeft = "{0} enemies left";
    public const string EnemyLeft = "1 enemy left";
    public const string SomeDown = "{0} down";
    public const string SomeNeutral = "{0} neutral";
    // U: weapon, power, stamina (FightCues)
    public const string Fists = "fists";
    public const string Condition = "condition {0}";
    public const string Unbreakable = "won't break";
    public const string Shots = "{0} shots";
    public const string OneShot = "1 shot";
    public const string NoShots = "no shots";
    public const string EndlessShots = "endless shots";
    public const string PowerOf = "power {0} of {1}";
    public const string PowerIs = "power {0}";
    public const string Ready = "ready: {0}";
    public const string Stamina = "stamina {0}";
    public const string RadarOn = "enemy sounds on";
    public const string RadarOff = "enemy sounds off";
    public const string SeekOff = "weapon guide off";
    public const string NoWeapons = "no loose weapons";
    // Mod challenges at the end of the arena's challenge list (ArenaModes).
    public const string BlunderName = "the blind brawler's blunder";
    public const string DuelName = "the 1 vs 1 man";
    public const string DuelStart = "the 1 vs 1 man. one enemy at a time, as many as you can";
    public const string DuelGot = "you have {0}";
    public const string DuelKill = "{0} down";
    public const string DuelNext = "next opponent coming";
    public const string DuelTougher = "tougher opponents now";
    public const string DuelAnything = "from now on, anyone with anything";
    public const string HitLine = "{0} their {1}";
    public const string HitNice = "nice! ";
    public const string DeathSever = "nice! you cut their {0} off!";
    public const string DeathHeadPop = "nice! you popped their head!";
    public const string DeathExplode = "nice! you blew them to pieces!";
    public const string DeathFire = "they burned to death";
    public const string DeathPoison = "the poison finished them";
    public const string DuelOver = "the 1 vs 1 man is over. score {0}: {1} kills, {2} points for speed, {3} for weapons, {4} blocks, {5} thrown hits, {6} running hits.";
    public const string DuelNewBest = "a new best, beating {0}.";
    public const string DuelFirstBest = "your first score.";
    public const string DuelBest = "your best is {0}.";
    public const string BlunderStart = "the blind brawler's blunder. {0} fights. weapons fall from the sky";
    public const string CantReach = "can't reach {0}";
    public const string SeekHigh = "up high";
    public const string SeekJump = "it's above you, jump";
    // Path sounds (N, Shift+N).
    public const string PathsOn = "path sounds on";
    public const string PathsOff = "path sounds off";

    /// <summary>"open ahead and left; door behind; blocked right".</summary>
    public static string PathsAround(List<string> open, List<string> door, List<string> tight, List<string> blocked)
    {
        var parts = new List<string>();
        void Add(string what, List<string> where)
        {
            if (where.Count == 0) return;
            var last = where[^1];
            parts.Add(what + " " + (where.Count == 1 ? last : string.Join(", ", where.Take(where.Count - 1)) + " and " + last));
        }
        Add("open", open);
        Add("door", door);
        Add("a little room", tight);
        Add("blocked", blocked);
        return string.Join("; ", parts);
    }

    public const string OpenWays = "open: {0}";
    public const string LeadsTo = "to {0}";
    public const string Unexplored = "unexplored";
    // Fixed compass directions, by Spatial.Point.
    public static readonly string[] CompassPoints =
        { "north", "north east", "east", "south east", "south", "south west", "west", "north west" };
    public const string Facing = "{0}, {1} degrees";
    public const string WallsAllRound = "walls close all round";
    public const string Far = "far";
    public const string Narrow = "narrow";
    public const string Traps1 = "1 trap on the floor";
    public const string TrapsN = "{0} traps on the floor";

    // The Beneath (BeneathWatch, BeneathSpots).
    public const string BnRunStart = "lift down to the Beneath";
    public const string BnUpgrades = "upgrade shop";
    public const string BnClass = "{0} class";
    public const string BnClassLocked = "empty class stand";
    public const string BnSelected = "selected";
    public const string BnClassInfo = "{0}. health {1} percent, damage {2}, speed {3}, weapon strength {4}";
    public const string BnAbility = "ability: {0}";
    public const string BnPowers = "powers: {0}";
    public const string BnShop = "shop";
    public const string BnEnchant = "enchanting station";
    public const string BnGuidingLight = "guiding light station";
    public const string BnSummon = "pursuer heart";
    public const string BnChestGold = "sacrifice chest, takes gold";
    public const string BnChestHealth = "sacrifice chest, takes health";
    public const string BnChallengeChest = "challenge chest";
    public const string BnChallenge = "challenge room";
    public const string BnCaptive = "captive";
    public const string BnCapture = "pursuer trap";
    public const string BnAltar = "altar";
    public const string BnIronMaiden = "iron maiden";
    public const string BnShortcut = "shortcut portal";
    public const string BnBossDoor = "big door";
    public const string BnLadder = "ladder";
    public const string BnDisplayCase = "display case";
    public const string BnUsed = "used";
    public const string BnOpen = "open";
    public const string BnClosed = "closed";
    public const string BnGold = "{0} gold";
    public const string BnEnergy = "{0} energy";
    public const string BnShard = "1 shard";
    public const string BnShards = "{0} shards";
    public const string BnSpent = "{0} gold spent, {1} left";
    public const string BnTooDear = "not enough gold, you have {0}";
    public const string BnBought = "bought {0}";
    public const string BnExitOpen = "exit open";
    public const string BnExitIn = "exit opens in {0}, or for {1} gold";
    public const string BnPursuer = "pursuer";
    public const string BnPursuerHere = "a pursuer is after you";
    public const string BnBoss = "boss {0} percent";
    public const string BnHub = "the facility";
    public const string BnRank = "rank {0}";
    public const string BnNotHere = "not in the Beneath";
    public const string Minute = "{0} minute";
    public const string Minutes = "{0} minutes";
    public const string Second = "{0} second";
    public const string Seconds = "{0} seconds";

    // What a workshop level's button is wired to (LevelButtons).
    public const string LbWins = "wins the level";
    public const string LbFight1 = "starts a fight with 1 enemy";
    public const string LbFightN = "starts a fight with {0} enemies";
    public const string LbMoves1 = "moves something";
    public const string LbMovesN = "moves {0} things";
    public const string LbTeleporter = "switches a teleporter";
    public const string LbTraps = "switches traps";
    public const string LbLights = "switches lights";
    public const string LbMusic = "changes the music";
    public const string LbTracker = "switches an enemy counter";
    public const string LbOther = "switches {0} other things";
    public const string LbNothing = "not wired to anything";

    // Workshop levels list (WorkshopMenu).
    public const string WsOpen = "workshop levels.";
    public const string WsHint = "left and right for tabs, enter to play or subscribe, I for details, F favourite, U or D to vote, delete to unsubscribe, escape to close.";
    public const string WsClosed = "level list closed. L to reopen";
    public const string WsSubscribed = "subscribed";
    public const string WsFavourites = "favourites";
    public const string WsPopular = "popular this month";
    public const string WsTopRated = "top rated";
    public const string WsNewest = "newest";
    public const string WsSearch = "search the workshop";
    public const string WsOneLevel = "1 level";
    public const string WsLevels = "{0} levels";
    public const string WsEmpty = "no levels here";
    public const string WsLoading = "loading from steam";
    public const string WsOffline = "steam did not answer. try again in a moment";
    public const string WsMore = "more results";
    public const string WsMoreLoaded = "{0} more.";
    public const string WsUntitled = "untitled level";
    public const string WsIsSubscribed = "subscribed";
    public const string WsIsFavourite = "favourite";
    public const string WsNotPlayed = "not played";
    public const string WsSearchBox = "search box, {0}. type words, then enter";
    public const string WsBlank = "blank";
    public const string WsSpace = "space";
    public const string WsTypeFirst = "type something to search for first";
    public const string WsDownloading = "{0} is still downloading, {1} percent";
    public const string WsSubscribing = "subscribed to {0}. it downloads now and shows up in the subscribed tab. press enter on it again to play";
    public const string WsFavAdded = "{0} added to favourites";
    public const string WsFavRemoved = "{0} removed from favourites";
    public const string WsVotedUp = "voted {0} up";
    public const string WsVotedDown = "voted {0} down";
    public const string WsNotSubscribed = "not subscribed";
    public const string WsConfirmUnsub = "press delete again to unsubscribe from {0}";
    public const string WsUnsubscribed = "unsubscribed from {0}";
    public const string WsVotes = "{0} up votes, {1} down";
    public const string WsMade = "made {0}";
    public const string WsSize = "{0} megabytes";

    // Audio description of the story scenes (Cutscenes). Only what the picture shows at that moment.
    public const string CsLift = "You ride a wide open freight lift down a long sloping shaft of grey metal. Thick pipes run along the left side.";
    public const string CsLiftArches = "Blue steel arches slide past, one after another.";
    public const string CsLiftHall = "The shaft opens into an underground hall with blue girders. At the far end a red beam of energy glows in a deep pit of rock.";
    public const string CsLiftStops = "The lift stops and its front barrier folds down.";
    public const string CsNecro = "The gate shuts behind you, and the big gate ahead sinks slowly into the floor.";
    public const string CsNecroRoom = "Beyond it is a round stone arena with four square pillars, ringed by rows of dark arches. The floor is covered in blood and bodies.";
    public const string CsNecroFight = "The Necromancer stands in the middle. Eight minions, four on the floor and four on the ledges, hold up a shield around it.";
    public const string CsNecroDead = "The Necromancer falls, and its staff breaks to pieces.";
    public const string CsIsland = "Thick orange strands of fungus close the way behind you, and the ones ahead pull apart.";
    public const string CsIslandRoom = "Ahead is bare brown ground with cracks and glowing pools of green and pale blue. Tentacles come up through holes in the ground.";
    public const string CsIslandDead = "The last tentacle dies. The ground shakes, and blood sprays out of it.";
    public const string CsTrickster = "A stone arena with tiers of seats, barred gates and red banners all around. The Trickster waits inside.";
    public const string CsTricksterSpin = "The Trickster's head spins faster and faster.";
    public const string CsTricksterDead = "The Trickster explodes.";
    public const string CsEnd = "Your view turns to a throne on a wide stone platform. On it sits The End, a giant of black stone twice your height, glowing red through its cracks.";
    public const string CsEndBeam = "Behind you a huge pale red beam rises out of sight.";
    public const string CsEndWay = "Behind you, the way you came breaks up and sinks.";
    public const string CsEndFight = "The End is on its feet and the throne is gone. Red cracks spread over the ground, and it rains blood.";
    public const string CsPillars = "Two pillars send beams to The End, and a shield closes around it. It goes to a throne at the back.";
    public const string CsPillarsGone = "The two pillars sink. The End stands up again.";
    public const string CsKatana = "Your katana leaves your hand and hangs in the air in front of The End.";
    public const string CsEnding = "The End is dead, and everything shakes. Your view leaves the ground and drifts to the red beam.";
    public const string CsEndingRise = "You rise up the beam, looking straight down at the platform. Everything slowly turns white.";
    public const string CsEndingBlack = "The white turns to black.";
    public const string CsAltar = "Your artifact leaves your hand and floats up over the altar, next to the one that lies there.";
    public const string CsAltarJoin = "The two pieces close into one. It spins faster, rises and glows.";
    public const string CsFade = "The picture fades to black.";
    public const string CsDoor = "You turn to the great door and reach out to it.";
    public const string CsDoorSymbol = "A symbol on the door lights up, then a second one.";
    public const string CsDoorGlow = "The rest of the door glows.";
    public const string CsDoorOpen = "The door opens.";
    public const string CsMaiden = "The iron maiden pulls you in, and its doors shut on you.";
    public const string CsCaptive = "The cage is open. The captive vanishes in a flash.";
    public const string CsCredits = "A beach at night under dark cliffs. Out at sea a red beam of energy climbs into the sky.";
    public const string CsCreditsWon = "A beach at night under dark cliffs. Out at sea a red beam climbs into the sky, and a figure shoots up out of the water beside it.";
    public const string CsBeamFades = "The beam is fading.";
    public const string CsBeamGone = "The beam is gone.";
    public const string CsBodyFalls = "A body drops out of the sky onto the beach.";
}
