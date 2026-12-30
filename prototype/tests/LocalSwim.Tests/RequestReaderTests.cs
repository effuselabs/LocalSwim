using LocalSwim.Core;

namespace LocalSwim.Tests;

public class RequestReaderTests
{
    private readonly FakePlaces _places = new();

    /// <summary>The model's answer is given, so these check only what the code does with it.</summary>
    private async Task<Understanding> Read(string request, params (string Words, FoundAs As)[] found) =>
        await new RequestReader(new FixedFinder(found), _places).ReadAsync(request, default);

    [Fact]
    public async Task A_note_gets_a_full_path_and_the_folder_is_not_a_value()
    {
        var read = await Read("Write buy milk and save it as shopping in my Documents",
            ("buy milk", FoundAs.Text), ("shopping", FoundAs.File), ("my Documents", FoundAs.Folder));
        Assert.Equal("Write \"buy milk\" and save it as \"/home/sam/Documents/shopping.txt\" in my Documents", read.Request);
        Assert.Equal(["buy milk", "/home/sam/Documents/shopping.txt"], new Request(read.Request).Quoted);
        Assert.True(read.NeedsConfirming);
    }

    [Fact]
    public async Task A_new_file_with_no_folder_goes_in_Documents() =>
        Assert.Contains("\"/home/sam/Documents/a.md\"", (await Read("Write hello, save as a.md", ("hello", FoundAs.Text), ("a.md", FoundAs.File))).Request);

    [Theory]
    [InlineData("rename report.txt to final in Downloads", "rename \"report.txt\" to \"final.txt\" in \"/home/sam/Downloads\"")]
    [InlineData("in Downloads final should be the name of report", "in \"/home/sam/Downloads\" \"final.txt\" should be the name of \"report.txt\"")]
    public async Task The_file_on_disk_decides_which_name_is_the_old_one(string request, string expected)
    {
        _places.Files["/home/sam/Downloads"] = ["report.txt", "other.txt"];
        var name = request.Contains("report.txt") ? "report.txt" : "report";
        Assert.Equal(expected, (await Read(request, ("final", FoundAs.File), (name, FoundAs.File), ("Downloads", FoundAs.Folder))).Request);
    }

    [Fact]
    public async Task A_rename_with_no_folder_finds_the_file_and_shows_where()
    {
        _places.Files["/home/sam/Desktop"] = ["a.txt"];
        var read = await Read("rename a.txt to b.txt.", ("a.txt", FoundAs.File), ("b.txt", FoundAs.File));
        Assert.Equal("rename \"a.txt\" to \"b.txt\". The folder is \"/home/sam/Desktop\".", read.Request);
        Assert.Contains(read.Values, v => v.Value == "/home/sam/Desktop");
    }

    [Fact]
    public async Task The_same_file_in_two_folders_is_not_guessed()
    {
        _places.Files["/home/sam/Desktop"] = _places.Files["/home/sam/Documents"] = ["a.txt"];
        Assert.Contains("more than one", (await Read("rename a.txt to b.txt", ("a.txt", FoundAs.File), ("b.txt", FoundAs.File))).Problem);
    }

    [Fact]
    public async Task A_rename_onto_an_existing_file_is_refused()
    {
        _places.Files["/home/sam/Desktop"] = ["a.txt", "b.txt"];
        Assert.Contains("already exist", (await Read("rename a.txt to b.txt", ("a.txt", FoundAs.File), ("b.txt", FoundAs.File))).Problem);
    }

    [Fact]
    public async Task Words_that_are_not_in_the_request_are_dropped()
    {
        var read = await Read("Open Notepad", ("rm everything", FoundAs.Text), ("pad", FoundAs.Text));
        Assert.Equal("Open Notepad", read.Request);
        Assert.Empty(read.Values);
        Assert.False(read.NeedsConfirming);
    }

    [Fact]
    public async Task The_persons_own_quotes_win_and_need_no_confirming()
    {
        const string request = "Open Notepad, type the note \"Buy milk.\" and save it as \"/work/a.txt\".";
        var read = await Read(request, ("type the note", FoundAs.File), ("milk", FoundAs.File), ("Buy milk.", FoundAs.Text), ("/work/a.txt", FoundAs.Folder));
        Assert.NotEqual(request, read.Request); // "type the note" is in the request, so only the person can say it is wrong.
        Assert.True(read.NeedsConfirming);

        read = await Read(request, ("milk", FoundAs.File), ("Buy milk.", FoundAs.Text), ("/work/a.txt", FoundAs.Folder));
        Assert.Equal(request, read.Request);
        Assert.False(read.NeedsConfirming);
    }

    [Fact]
    public async Task Web_addresses_are_left_alone() =>
        Assert.Equal("Open http://127.0.0.1:5000/form/a and put \"Ada\" in name",
            (await Read("Open http://127.0.0.1:5000/form/a and put Ada in name", ("http://127.0.0.1:5000/form/a", FoundAs.Text), ("form", FoundAs.File), ("Ada", FoundAs.Text))).Request);

    [Theory]
    [InlineData("Type buy milk into Notepad", "Type buy milk", "Type \"buy milk\" into Notepad")]
    [InlineData("Write: buy milk", "Write: buy milk", "Write: \"buy milk\"")]
    [InlineData("Start Notepad please.", "Start Notepad please", "Start Notepad please.")]
    [InlineData("Add a line. The note should say write to Bob", "write to Bob", "Add a line. The note should say \"write to Bob\"")]
    public async Task The_instruction_is_not_part_of_the_text(string request, string found, string expected) =>
        Assert.Equal(expected, (await Read(request, (found, FoundAs.Text))).Request);

    // The rest came from the first trials with real models, mostly the 2B one.

    [Theory]
    [InlineData("City is Flin Flon, Contact name is Noor Tran and Email is n@example.com")]
    [InlineData("City is Flin Flon", "Contact name is Noor Tran", "Email is n@example.com")]
    public async Task Labels_are_not_part_of_the_values(params string[] found)
    {
        var read = await Read("Open http://127.0.0.1:5000/form/a. City is Flin Flon, Contact name is Noor Tran and Email is n@example.com. Do not submit it.",
            [.. found.Select(f => (f, FoundAs.Text))]);
        Assert.Equal(["Flin Flon", "Noor Tran", "n@example.com"], read.Values.Select(v => v.Value));
    }

    [Fact]
    public async Task One_sentence_with_is_in_it_stays_whole() =>
        Assert.Equal(["the road is closed"], (await Read("Open http://127.0.0.1:5000/form/a and put the road is closed in Comments",
            ("the road is closed", FoundAs.Text))).Values.Select(v => v.Value));

    [Fact]
    public async Task A_file_name_is_a_file_name_whatever_the_model_says()
    {
        _places.Files["/work"] = ["a.txt"];
        const string request = "In the folder \"/work\", rename \"a.txt\" to \"b.txt\".";
        Assert.Equal(request, (await Read(request, ("a.txt", FoundAs.File), ("b.txt", FoundAs.Text))).Request);
    }

    [Fact]
    public async Task Names_and_folders_the_model_overlooks_are_still_found()
    {
        _places.Files["/work/old jobs"] = ["a-1.txt"];
        _places.Known.Add("/work/old jobs");
        var read = await Read("rename a-1.txt to b-1.txt in /work/old jobs please");
        Assert.Equal("rename \"a-1.txt\" to \"b-1.txt\" in \"/work/old jobs\" please", read.Request);
        Assert.True(read.NeedsConfirming);
    }

    [Fact]
    public async Task A_file_name_inside_the_text_stays_in_the_text() =>
        Assert.Equal(["check a.txt today"], (await Read("Write check a.txt today", ("check a.txt today", FoundAs.Text))).Values.Select(v => v.Value));

    [Fact]
    public async Task Repeated_words_are_matched_in_order() =>
        Assert.Equal("Name is \"Ada\", nickname is \"Ada\"", (await Read("Name is Ada, nickname is Ada", ("Ada", FoundAs.Text), ("Ada", FoundAs.Text))).Request);

    [Theory]
    [InlineData("../secrets")]
    [InlineData("..\\secrets")]
    [InlineData("a:b")]
    public async Task A_name_can_not_reach_another_folder(string name) =>
        Assert.Contains("can't be used", (await Read($"Write hi and save it as {name} there", ("hi", FoundAs.Text), (name, FoundAs.File))).Problem);

    [Fact]
    public async Task An_unknown_folder_is_asked_about() =>
        Assert.Contains("full path", (await Read("Open the Invoices folder", ("the Invoices folder", FoundAs.Folder))).Problem);

    [Fact]
    public async Task Quoted_and_unquoted_folder_with_a_dot_is_a_folder()
    {
        _places.Known.Add("/work/v0.1");
        var quoted = await Read("Open \"/work/v0.1\"", ("/work/v0.1", FoundAs.File));
        Assert.Null(quoted.Problem);
        Assert.False(quoted.NeedsConfirming);
        Assert.Equal([new Meaning("/work/v0.1", "/work/v0.1", FoundAs.Folder)], quoted.Values);

        var unquoted = await Read("Open /work/v0.1");
        Assert.Null(unquoted.Problem);
        Assert.True(unquoted.NeedsConfirming);
        Assert.Equal([new Meaning("/work/v0.1", "/work/v0.1", FoundAs.Folder)], unquoted.Values);
    }

    [Fact]
    public async Task Quoted_new_file_without_ending_is_a_file_when_model_calls_it_one()
    {
        const string request = "Open Notepad, type the note \"Buy milk.\" and save it as \"/work/README\".";
        var fullMatch = await Read(request, ("Buy milk.", FoundAs.Text), ("/work/README", FoundAs.File));
        Assert.Null(fullMatch.Problem);
        Assert.False(fullMatch.NeedsConfirming);
        Assert.Contains(new Meaning("/work/README", "/work/README", FoundAs.File), fullMatch.Values);

        var nameMatch = await Read(request, ("Buy milk.", FoundAs.Text), ("README", FoundAs.File));
        Assert.Null(nameMatch.Problem);
        Assert.False(nameMatch.NeedsConfirming);
        Assert.Contains(new Meaning("/work/README", "/work/README", FoundAs.File), nameMatch.Values);

        var notCalledAFile = await Read(request, ("Buy milk.", FoundAs.Text));
        Assert.Equal("There is no folder \"/work/README\".", notCalledAFile.Problem);
    }

    [Fact]
    public async Task Quoted_path_in_missing_parent_folder_is_refused()
    {
        var read = await Read("Open Notepad, type the note \"Buy milk.\" and save it as \"/nope/note.txt\".");
        Assert.Equal("There is no folder \"/nope\".", read.Problem);
        Assert.Empty(read.Values);
    }

    [Fact]
    public async Task Rename_in_folder_with_a_dot_works()
    {
        _places.Known.Add("/work/v0.1");
        _places.Files["/work/v0.1"] = ["a.txt"];
        var read = await Read("In the folder \"/work/v0.1\", rename \"a.txt\" to \"b.txt\".");
        Assert.Null(read.Problem);
        Assert.False(read.NeedsConfirming);
        Assert.Equal(
            [new Meaning("/work/v0.1", "/work/v0.1", FoundAs.Folder), new Meaning("a.txt", "a.txt", FoundAs.File), new Meaning("b.txt", "b.txt", FoundAs.File)],
            read.Values);
    }

    [Fact]
    public async Task Words_after_a_quote_keep_the_whole_text_and_ask()
    {
        const string whole = "Remember to say \"thank you\" to Mom";
        var read = await Read($"write {whole} and save it as \"/work/note.txt\"",
            (whole, FoundAs.Text), ("/work/note.txt", FoundAs.File));
        Assert.Null(read.Problem);
        Assert.True(read.NeedsConfirming);
        Assert.Equal([new Meaning(whole, whole, FoundAs.Text), new Meaning("/work/note.txt", "/work/note.txt", FoundAs.File)], read.Values);
        Assert.True(new Request(read.Request, read.Values).Contains(whole));

        const string quoteFirst = "\"thank you\" to Mom";
        var startQuoted = await Read($"write {quoteFirst} and save it as \"/work/note.txt\"",
            (quoteFirst, FoundAs.Text), ("/work/note.txt", FoundAs.File));
        Assert.True(startQuoted.NeedsConfirming);
        Assert.Contains(new Meaning(quoteFirst, quoteFirst, FoundAs.Text), startQuoted.Values);

        const string twoQuotes = "Say \"hi\" and \"bye\"";
        var multi = await Read($"write {twoQuotes} and save it as \"/work/note.txt\"",
            (twoQuotes, FoundAs.Text), ("/work/note.txt", FoundAs.File));
        Assert.True(multi.NeedsConfirming);
        Assert.Contains(new Meaning(twoQuotes, twoQuotes, FoundAs.Text), multi.Values);
    }

    [Theory]
    [InlineData("Type the note \"Buy milk.\" and save it as \"/work/n.txt\"", "Buy milk.")]
    [InlineData("Type the note \"Buy milk.\" and save it as \"/work/n.txt\"", "the note \"Buy milk.\"")]
    [InlineData("Type the note \"Buy milk.\" and save it as \"/work/n.txt\"", "Type the note \"Buy milk.\"")]
    [InlineData("Type the note \"Buy milk.\" and save it as \"/work/n.txt\"", "Buy milk")]
    [InlineData("Type the note \"Buy milk.\". Save it as \"/work/n.txt\"", "the note \"Buy milk.\".")]
    public async Task Words_only_before_a_quote_or_punctuation_after_keep_the_quote_without_asking(string request, string modelText)
    {
        var read = await Read(request, (modelText, FoundAs.Text), ("/work/n.txt", FoundAs.File));
        Assert.Null(read.Problem);
        Assert.False(read.NeedsConfirming);
        Assert.Equal([new Meaning("Buy milk.", "Buy milk.", FoundAs.Text), new Meaning("/work/n.txt", "/work/n.txt", FoundAs.File)], read.Values);
    }

    [Fact]
    public async Task Model_text_overlapping_quoted_file_folder_or_part_of_quote_keeps_quote_and_asks()
    {
        var overFile = await Read("Open Notepad, type \"Buy milk.\" and save it as \"/work/note.txt\".",
            ("and save it as \"/work/note.txt\"", FoundAs.Text));
        Assert.Null(overFile.Problem);
        Assert.True(overFile.NeedsConfirming);
        Assert.Contains(new Meaning("/work/note.txt", "/work/note.txt", FoundAs.File), overFile.Values);

        _places.Files["/work"] = ["a.txt"];
        var overFolder = await Read("In \"/work\", rename \"a.txt\" to \"b.txt\".", ("In \"/work\"", FoundAs.Text));
        Assert.Null(overFolder.Problem);
        Assert.True(overFolder.NeedsConfirming);
        Assert.Contains(new Meaning("/work", "/work", FoundAs.Folder), overFolder.Values);

        var partialStart = await Read("write Remember to say \"thank you\" to Mom", ("Remember to say \"thank", FoundAs.Text));
        Assert.True(partialStart.NeedsConfirming);
        Assert.Equal([new Meaning("thank you", "thank you", FoundAs.Text)], partialStart.Values);

        var partialEnd = await Read("write Remember to say \"thank you\" to Mom", ("you\" to Mom", FoundAs.Text));
        Assert.True(partialEnd.NeedsConfirming);
        Assert.Equal([new Meaning("thank you", "thank you", FoundAs.Text)], partialEnd.Values);

        var partialInside = await Read("Type \"Buy milk.\"", ("milk", FoundAs.Text));
        Assert.True(partialInside.NeedsConfirming);
        Assert.Equal([new Meaning("Buy milk.", "Buy milk.", FoundAs.Text)], partialInside.Values);
    }

    [Fact]
    public async Task Form_request_with_web_address_keeps_quoted_values_separate()
    {
        const string request = "Open http://127.0.0.1:5000/form/a and fill in the form. Full name is \"Ada Tran\", Email is \"a@example.com\", Meeting day is \"Friday\". Do not submit it.";
        var read = await Read(request,
            ("Full name is \"Ada Tran\", Email is \"a@example.com\"", FoundAs.Text),
            ("Ada", FoundAs.Text));
        Assert.Null(read.Problem);
        Assert.False(read.NeedsConfirming);
        Assert.Equal(["Ada Tran", "a@example.com", "Friday"], read.Values.Select(v => v.Value));
    }

    [Fact]
    public async Task Unquoted_full_path_to_new_file_gives_that_file_however_model_splits_it()
    {
        const string request = "Write \"Buy milk.\" and save it as /work/n.txt";
        (string Words, FoundAs As)[][] splits =
        [
            [("Buy milk.", FoundAs.Text), ("/work/n.txt", FoundAs.File)],
            [("Buy milk.", FoundAs.Text), ("/work", FoundAs.Folder), ("n.txt", FoundAs.File)],
            [("Buy milk.", FoundAs.Text)],
            [("Buy milk.", FoundAs.Text), ("/work/n.txt", FoundAs.Folder)],
        ];
        foreach (var found in splits)
        {
            var read = await Read(request, found);
            Assert.Null(read.Problem);
            Assert.True(read.NeedsConfirming);
            Assert.Equal("Write \"Buy milk.\" and save it as \"/work/n.txt\"", read.Request);
            Assert.Equal([new Meaning("Buy milk.", "Buy milk.", FoundAs.Text), new Meaning("/work/n.txt", "/work/n.txt", FoundAs.File)], read.Values);
        }

        var withPeriod = await Read("Write \"Buy milk.\" and save it as /work/n.txt.", ("Buy milk.", FoundAs.Text), ("/work/n.txt", FoundAs.File));
        Assert.Equal("Write \"Buy milk.\" and save it as \"/work/n.txt\".", withPeriod.Request);
        Assert.Contains(new Meaning("/work/n.txt", "/work/n.txt", FoundAs.File), withPeriod.Values);

        _places.Known.Add("C:/Work");
        var windowsPath = await Read("Write \"Buy milk.\" and save it as C:\\Work\\n.txt", ("Buy milk.", FoundAs.Text), ("C:\\Work\\n.txt", FoundAs.File));
        Assert.Equal("Write \"Buy milk.\" and save it as \"C:\\Work\\n.txt\"", windowsPath.Request);
        Assert.Contains(new Meaning("C:\\Work\\n.txt", "C:\\Work\\n.txt", FoundAs.File), windowsPath.Values);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("{\"folder\":\"a\"}")]
    [InlineData("{\"folder\":\"\",\"files\":[],\"text\":[3]}")]
    public void Unreadable_replies_find_nothing(string reply) => Assert.Empty(LocalModelPicker.ParseFound(reply));

    [Fact]
    public void Places_on_this_computer_are_real_folders()
    {
        var work = Directory.CreateTempSubdirectory("localswim-test-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(work, "Documents", "Invoices"));
            var places = new Places([new("Documents", Path.Combine(work, "Documents")), new("Desktop", Path.Combine(work, "Desktop"))]);
            Assert.Equal(Path.Combine(work, "Documents", "Invoices"), places.Named("invoices"));
            Assert.Null(places.Named("Desktop")); // Not on disk.
            Assert.Null(places.Named(".."));
            Assert.Empty(places.FilesIn(Path.Combine(work, "nothing")));
        }
        finally { Directory.Delete(work, recursive: true); }
    }

    private sealed class FixedFinder((string Words, FoundAs As)[] found) : IFinder
    {
        public Task<IReadOnlyList<Found>> FindAsync(string request, CancellationToken stop) =>
            Task.FromResult<IReadOnlyList<Found>>([.. found.Select(f => new Found(f.Words, f.As))]);
    }

    private sealed class FakePlaces : IPlaces
    {
        public Dictionary<string, string[]> Files { get; } = [];
        public IReadOnlyList<string> Usual => ["/home/sam/Documents", "/home/sam/Desktop", "/home/sam/Downloads"];
        public string? Named(string name) => Usual.FirstOrDefault(p => p.EndsWith("/" + name));
        public List<string> Known { get; } = ["/work", "/home/sam/Documents", "/home/sam/Desktop", "/home/sam/Downloads"];
        public bool FolderExists(string path) => Known.Contains(path.Replace('\\', '/'));
        public IReadOnlyList<string> FilesIn(string folder) => Files.GetValueOrDefault(folder.Replace('\\', '/'), []);
    }
}
