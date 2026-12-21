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
    public const string ExitDoor = "exit door";
    public const string Door = "door";
    public const string EnemiesLeft = "{0} enemies left";
    public const string RadarOn = "enemy sounds on";
    public const string RadarOff = "enemy sounds off";
    public const string SeekOff = "weapon guide off";
    public const string NoWeapons = "no loose weapons";
    public const string BlunderOn = "the blind brawler's blunder on. start any arena challenge to play it";
    public const string BlunderOff = "the blind brawler's blunder off";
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
}
