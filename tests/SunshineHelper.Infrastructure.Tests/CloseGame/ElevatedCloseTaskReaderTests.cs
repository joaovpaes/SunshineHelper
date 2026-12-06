using Shouldly;
using SunshineHelper.Infrastructure.CloseGame;
using Xunit;

namespace SunshineHelper.Infrastructure.Tests.CloseGame;

/// <summary>Reads task definitions built in memory with the real Task Scheduler service; nothing is
/// registered on the machine.</summary>
public sealed class ElevatedCloseTaskReaderTests
{
    private const int ExecAction = 0;
    private const string Program = @"C:\Program Files\SunshineHelper\SunshineHelper.Elevated.exe";

    [Fact]
    public void Le_o_programa_de_uma_definicao_com_uma_acao()
    {
        ReadPathOf(Program).ShouldBe(Program);
    }

    [Fact]
    public void Definicao_sem_acao_ou_com_mais_de_uma_nao_diz_programa()
    {
        ReadPathOf().ShouldBeNull();
        ReadPathOf(Program, Program).ShouldBeNull();
    }

    private static string? ReadPathOf(params string[] programs)
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")!)!;
        service.Connect();
        dynamic definition = service.NewTask(0);
        foreach (string program in programs)
        {
            dynamic action = definition.Actions.Create(ExecAction);
            action.Path = program;
        }

        return ElevatedCloseTaskReader.ActionPath((object)definition);
    }
}
