using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using LeagueMaster.Core.Exceptions;
using LeagueMaster.Core.Models;
using LeagueMaster.Core.Services;
using LeagueMaster.Data;

namespace LeagueMaster.App;

public partial class MainWindow : Window
{
    private readonly CompetitionService competitions;
    private readonly TeamService teams;
    private readonly MatchService matches;
    private readonly ReportService reports;
    private readonly DataGrid competitionList = Grid(), participantList = Grid(), teamList = Grid(), playerList = Grid(), matchList = Grid(), standings = Grid();
    private readonly TextBox competitionSearch = Field(), competitionName = Field(), teamSearch = Field(), teamName = Field(), playerName = Field(), matchSearch = Field(), date = Field(), homeScore = Field(), awayScore = Field();
    private readonly ComboBox registrationTeam = Choice(), matchCompetition = Choice(), homeTeam = Choice(), awayTeam = Choice(), reportCompetition = Choice();
    private readonly TextBlock statistics = new() { Margin = new Thickness(4) };

    public MainWindow(ConnectionStringProvider connectionProvider)
    {
        competitions = new CompetitionService(new CompetitionRepository(connectionProvider));
        teams = new TeamService(new TeamRepository(connectionProvider), new PlayerRepository(connectionProvider));
        matches = new MatchService(new MatchRepository(connectionProvider));
        reports = new ReportService(new ReportRepository(connectionProvider));
        InitializeComponent();
        BuildInterface();
        Loaded += async (_, _) => await RunAsync(RefreshAll);
    }

    private static DataGrid Grid() => new() { AutoGenerateColumns = true, IsReadOnly = true, SelectionMode = DataGridSelectionMode.Single, MinHeight = 110, Height = 160, Margin = new Thickness(4), CanUserAddRows = false };
    private static TextBox Field() => new() { Width = 160, Margin = new Thickness(4), VerticalContentAlignment = VerticalAlignment.Center };
    private static ComboBox Choice() => new() { Width = 170, Margin = new Thickness(4), DisplayMemberPath = "Name", SelectedValuePath = "Id" };
    private static WrapPanel Row(params UIElement[] elements) { var row = new WrapPanel(); foreach (var element in elements) row.Children.Add(element); return row; }
    private static TextBlock Label(string text) => new() { Text = text, Margin = new Thickness(4), VerticalAlignment = VerticalAlignment.Center };
    private static StackPanel Panel() => new() { Margin = new Thickness(8) };
    private static T Selected<T>(DataGrid grid, string message) where T : class => grid.SelectedItem as T ?? throw new BusinessRuleException(message);
    private static int Chosen(ComboBox box, string message) => box.SelectedValue is int id ? id : throw new BusinessRuleException(message);
    private static void SetItems(DataGrid grid, System.Collections.IEnumerable items) { grid.ItemsSource = items; }

    private Button Button(string text, Func<Task> action, bool confirm = false)
    {
        var button = new Button { Content = text, Margin = new Thickness(4), Padding = new Thickness(8, 3, 8, 3) };
        button.Click += async (_, _) =>
        {
            if (confirm && MessageBox.Show("Операция необратима. Продолжить?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            await RunAsync(action);
        };
        return button;
    }

    private async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (BusinessRuleException ex) { StatusText.Text = ex.Message; MessageBox.Show(ex.Message, "Операция не выполнена", MessageBoxButton.OK, MessageBoxImage.Warning); }
        catch (DataAccessException ex) { StatusText.Text = ex.Message; MessageBox.Show(ex.Message, "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error); }
        catch (Exception) { StatusText.Text = "Операция не выполнена."; MessageBox.Show("Операция не выполнена. Проверьте данные и подключение.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void AddTab(string title, StackPanel panel) => SectionsTab.Items.Add(new TabItem { Header = title, Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto } });
    private void Done(string message) { StatusText.Text = message; MessageBox.Show(message, "LeagueMaster", MessageBoxButton.OK, MessageBoxImage.Information); }
    private void BuildInterface()
    {
        var p = Panel(); var competitionEmpty = Label(""); var participantEmpty = Label("");
        p.Children.Add(Row(Label("Поиск турнира"), competitionSearch, Button("Найти", async () => await LoadCompetitions())));
        p.Children.Add(competitionList); p.Children.Add(competitionEmpty);
        p.Children.Add(Row(Label("Название"), competitionName,
            Button("Создать", async () => { await competitions.AddAsync(competitionName.Text); await RefreshAll(); Done("Турнир создан."); }),
            Button("Изменить", async () => { await competitions.RenameAsync(Selected<Competition>(competitionList, "Выберите турнир.").Id, competitionName.Text); await RefreshAll(); Done("Турнир изменён."); }),
            Button("Удалить", async () => { await competitions.DeleteAsync(Selected<Competition>(competitionList, "Выберите турнир.").Id); await RefreshAll(); Done("Турнир удалён."); }, true)));
        p.Children.Add(Label("Участники выбранного турнира")); p.Children.Add(participantList); p.Children.Add(participantEmpty);
        p.Children.Add(Row(Label("Команда"), registrationTeam,
            Button("Зарегистрировать", async () => { await competitions.RegisterTeamAsync(Selected<Competition>(competitionList, "Выберите турнир.").Id, Chosen(registrationTeam, "Выберите команду.")); await LoadParticipants(); Done("Команда зарегистрирована."); }),
            Button("Снять регистрацию", async () => { await competitions.UnregisterTeamAsync(Selected<Competition>(competitionList, "Выберите турнир.").Id, Selected<Participant>(participantList, "Выберите участника.").TeamId); await LoadParticipants(); Done("Регистрация снята."); }, true)));
        competitionList.SelectionChanged += async (_, _) => { if (competitionList.SelectedItem is Competition c) competitionName.Text = c.Name; await RunAsync(LoadParticipants); };
        competitionList.ItemsSourceChangedNotice(competitionEmpty); participantList.ItemsSourceChangedNotice(participantEmpty);
        AddTab("Турниры и участники", p);

        p = Panel(); var teamEmpty = Label(""); var playerEmpty = Label("");
        p.Children.Add(Row(Label("Поиск команды"), teamSearch, Button("Найти", async () => await LoadTeams()))); p.Children.Add(teamList); p.Children.Add(teamEmpty);
        p.Children.Add(Row(Label("Название"), teamName,
            Button("Создать", async () => { await teams.AddAsync(teamName.Text); await RefreshAll(); Done("Команда создана."); }),
            Button("Изменить", async () => { await teams.RenameAsync(Selected<Team>(teamList, "Выберите команду.").Id, teamName.Text); await RefreshAll(); Done("Команда изменена."); }),
            Button("Удалить", async () => { await teams.DeleteAsync(Selected<Team>(teamList, "Выберите команду.").Id); await RefreshAll(); Done("Команда удалена."); }, true)));
        p.Children.Add(Label("Состав выбранной команды")); p.Children.Add(playerList); p.Children.Add(playerEmpty);
        p.Children.Add(Row(Label("Имя игрока"), playerName,
            Button("Добавить", async () => { await teams.AddPlayerAsync(Selected<Team>(teamList, "Выберите команду.").Id, playerName.Text); await LoadPlayers(); Done("Игрок добавлен."); }),
            Button("Изменить", async () => { await teams.UpdatePlayerAsync(Selected<Player>(playerList, "Выберите игрока.").Id, playerName.Text); await LoadPlayers(); Done("Игрок изменён."); }),
            Button("Удалить", async () => { await teams.DeletePlayerAsync(Selected<Player>(playerList, "Выберите игрока.").Id); await LoadPlayers(); Done("Игрок удалён."); }, true)));
        teamList.SelectionChanged += async (_, _) => { if (teamList.SelectedItem is Team t) teamName.Text = t.Name; await RunAsync(LoadPlayers); };
        playerList.SelectionChanged += (_, _) => { if (playerList.SelectedItem is Player player) playerName.Text = player.Name; };
        teamList.ItemsSourceChangedNotice(teamEmpty); playerList.ItemsSourceChangedNotice(playerEmpty); AddTab("Команды и составы", p);

        p = Panel(); var matchEmpty = Label("");
        p.Children.Add(Row(Label("Турнир"), matchCompetition, Label("Поиск команды"), matchSearch, Button("Найти", async () => await LoadMatches()), Button("Все турниры", async () => { matchCompetition.SelectedIndex = -1; await LoadMatches(); })));
        p.Children.Add(matchList); p.Children.Add(matchEmpty);
        p.Children.Add(Row(Label("Хозяева"), homeTeam, Label("Гости"), awayTeam, Label("Дата и время"), date));
        p.Children.Add(Label("Дата и время в формате дд.мм.гггг чч:мм"));
        p.Children.Add(Row(Button("Создать матч", async () => { await matches.AddAsync(Draft()); await LoadMatches(); Done("Матч создан."); }),
            Button("Изменить матч", async () => { await matches.UpdateAsync(Selected<MatchInfo>(matchList, "Выберите матч.").Id, Draft()); await LoadMatches(); Done("Матч изменён."); }),
            Button("Удалить матч", async () => { await matches.DeleteAsync(Selected<MatchInfo>(matchList, "Выберите матч.").Id); await LoadMatches(); await LoadReport(); Done("Матч удалён."); }, true)));
        p.Children.Add(Row(Label("Счёт хозяев"), homeScore, Label("Счёт гостей"), awayScore, Button("Сохранить результат", async () => { var match = Selected<MatchInfo>(matchList, "Выберите матч."); if (!int.TryParse(homeScore.Text, out var h) || !int.TryParse(awayScore.Text, out var a)) throw new BusinessRuleException("Счёт должен состоять из целых неотрицательных чисел."); await matches.SaveResultAsync(new MatchResult(match.Id, h, a)); await LoadMatches(); await LoadReport(); Done("Результат сохранён."); })));
        matchCompetition.SelectionChanged += async (_, _) => await RunAsync(LoadMatchTeams);
        matchList.SelectionChanged += async (_, _) => { if (matchList.SelectedItem is MatchInfo m) { matchCompetition.SelectedValue = m.CompetitionId; await RunAsync(async () => { await LoadMatchTeams(); homeTeam.SelectedValue = m.HomeTeamId; awayTeam.SelectedValue = m.AwayTeamId; }); date.Text = m.ScheduledAt.ToString("dd.MM.yyyy HH:mm"); homeScore.Text = m.HomeScore?.ToString() ?? ""; awayScore.Text = m.AwayScore?.ToString() ?? ""; } };
        matchList.ItemsSourceChangedNotice(matchEmpty); AddTab("Календарь и результаты", p);

        p = Panel(); var standingEmpty = Label("");
        p.Children.Add(Row(Label("Турнир"), reportCompetition, Button("Показать", async () => await LoadReport()))); p.Children.Add(standings); p.Children.Add(standingEmpty); p.Children.Add(statistics);
        standings.ItemsSourceChangedNotice(standingEmpty); AddTab("Турнирная таблица и статистика", p);
    }

    private MatchDraft Draft()
    {
        if (!DateTime.TryParseExact(date.Text.Trim(), "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var scheduled)) throw new BusinessRuleException("Укажите дату и время в формате дд.мм.гггг чч:мм.");
        return new MatchDraft(Chosen(matchCompetition, "Выберите турнир."), Chosen(homeTeam, "Выберите хозяев."), Chosen(awayTeam, "Выберите гостей."), scheduled);
    }

    private async Task RefreshAll()
    {
        await LoadCompetitions(); await LoadTeams();
        var allCompetitions = await competitions.FindAsync(null); var allTeams = await teams.FindAsync(null);
        registrationTeam.ItemsSource = allTeams; matchCompetition.ItemsSource = allCompetitions; reportCompetition.ItemsSource = allCompetitions;
        await LoadMatches(); await LoadReport();
    }
    private async Task LoadCompetitions() => SetItems(competitionList, await competitions.FindAsync(competitionSearch.Text));
    private async Task LoadTeams() => SetItems(teamList, await teams.FindAsync(teamSearch.Text));
    private async Task LoadParticipants() => SetItems(participantList, competitionList.SelectedItem is Competition c ? await competitions.GetParticipantsAsync(c.Id) : Array.Empty<Participant>());
    private async Task LoadPlayers() => SetItems(playerList, teamList.SelectedItem is Team t ? await teams.GetPlayersAsync(t.Id) : Array.Empty<Player>());
    private async Task LoadMatches() => SetItems(matchList, await matches.FindAsync(new MatchFilter(matchCompetition.SelectedValue as int?, matchSearch.Text)));
    private async Task LoadMatchTeams()
    {
        var participants = matchCompetition.SelectedValue is int id ? await competitions.GetParticipantsAsync(id) : Array.Empty<Participant>();
        var choices = participants.Select(x => new Team(x.TeamId, x.TeamName)).ToArray(); homeTeam.ItemsSource = choices; awayTeam.ItemsSource = choices;
    }
    private async Task LoadReport()
    {
        if (reportCompetition.SelectedValue is not int id) { SetItems(standings, Array.Empty<StandingRow>()); statistics.Text = "Выберите турнир."; return; }
        SetItems(standings, await reports.GetStandingsAsync(id)); var result = await reports.GetMatchStatisticsAsync(id);
        statistics.Text = $"Матчей всего: {result.Total}; сыграно: {result.Played}; запланировано: {result.Scheduled}.";
    }
}

internal static class GridNotice
{
    public static void ItemsSourceChangedNotice(this DataGrid grid, TextBlock notice)
    {
        void Update() => notice.Text = grid.Items.Count == 0 ? "Нет данных или результатов по заданным условиям." : "";
        ((System.Collections.Specialized.INotifyCollectionChanged)grid.Items).CollectionChanged += (_, _) => Update();
        Update();
    }
}
