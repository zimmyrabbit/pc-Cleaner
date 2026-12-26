using System.Diagnostics;

namespace CleanSlate.Core.Capacity;

// Windows 업데이트 상태를 공식 API(WUA)로 묻는다. 인터넷에 접속하지 않고 이 PC에 저장된 목록만 본다.
public static class WindowsUpdateAgent
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(40);

    // Windows 새 버전은 이 프로그램들이 따로 설치하고, 그동안 IsBusy는 false로 나온다. (25H2 설치 중에 확인)
    private static readonly string[] Installers = ["WindowsUpdateBox", "SetupHost", "SetupPrep", "TiWorker"];

    // 받아 두고 아직 설치하지 않은 업데이트. 캐시를 지우면 Windows가 이것들을 처음부터 다시 받는다. 확인하지 못하면 null.
    public static List<string>? DownloadedButNotInstalled() => Ask<List<string>?>(() =>
    {
        dynamic session = Create("Microsoft.Update.Session");
        dynamic searcher = session.CreateUpdateSearcher();
        searcher.Online = false;
        dynamic updates = searcher.Search("IsInstalled=0 and IsHidden=0").Updates;

        var titles = new List<string>();
        for (var i = 0; i < (int)updates.Count; i++)
        {
            dynamic update = updates.Item(i);
            if ((bool)update.IsDownloaded)
                titles.Add((string)update.Title);
        }
        return titles;
    }, onError: null, onTimeout: null);

    // 답이 없으면 설치 중이라고 본다. 오류가 나면 업데이트 기능이 꺼졌거나 망가진 것이라 설치하고 있을 수 없다.
    public static bool IsInstalling() =>
        Installers.Any(name => Process.GetProcessesByName(name).Length > 0)
        || Ask(() => (bool)((dynamic)Create("Microsoft.Update.Installer")).IsBusy, onError: false, onTimeout: true);

    private static object Create(string progId) => Activator.CreateInstance(Type.GetTypeFromProgID(progId, throwOnError: true)!)!;

    // 업데이트 서비스가 꺼져 있거나 답이 늦어도 검사 전체가 멈추면 안 된다.
    public static T Ask<T>(Func<T> question, T onError, T onTimeout, TimeSpan? timeout = null)
    {
        try
        {
            var task = Task.Run(question);
            return task.Wait(timeout ?? Timeout) ? task.Result : onTimeout;
        }
        catch (AggregateException) { return onError; }
    }
}
