namespace CleanSlate.Core.Models;

public sealed record CapacityActionResult(bool Success, string Message)
{
    // 지금은 위험해서 손대지 않았다.
    public bool Skipped { get; init; }

    // 실행 중인 프로그램이 쓰고 있어 지우지 못한 파일.
    public IReadOnlyList<string> Left { get; init; } = [];
}
