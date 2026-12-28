using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using NewLife.AI.Clients;
using NewLife.AI.Clients.OpenAI;
using NewLife.AI.Models;
using NewLife.AI.Services;
using NewLife.AI.Tools;
using Xunit;

namespace NewLife.Cube.Tests.AI;

/// <summary>AI 助手流式工具名回归测试。验证服务商在参数分片重复下发完整工具名时，工具仍能正常执行并返回回答</summary>
public class AiChatStreamingToolNameTests
{
    [Fact(DisplayName = "AI 对话：流式工具名在参数分片重复下发时仍执行工具并返回回答")]
    public async Task Chat_RepeatedFullToolName_ExecutesToolAndReturnsAnswer()
    {
        const String toolName = "get_system_info";
        var client = new ScriptedChatClient();
        client.EnqueueStream(
            ToolDelta("call_1", 0, toolName, "{\"v\":"),
            ToolDelta("call_1", 0, toolName, "1}"));
        client.EnqueueStream(ContentDelta("系统运行正常"));
        var provider = new RecordingToolProvider(toolName);

        var events = await RunChatAsync(client, provider);

        Assert.Equal(toolName, Assert.Single(provider.Calls).Name);
        Assert.Equal("{\"v\":1}", provider.Calls[0].Arguments);
        Assert.Contains(events, e => e.Type == "content_delta" && e.Content?.Contains("系统运行正常") == true);
        Assert.DoesNotContain(events, e => e.Content?.Contains("AI 未返回有效结果") == true);

        var toolEvents = events.Where(e => e.Type is "tool_call_start" or "tool_call_done").ToList();
        Assert.NotEmpty(toolEvents);
        Assert.All(toolEvents, e => Assert.Equal(toolName, e.Name));
        Assert.Contains(toolEvents, e => e.Type == "tool_call_done");

        var secondRequest = Assert.IsType<ChatRequest>(Assert.Single(client.Requests.Skip(1)));
        var assistant = Assert.Single(secondRequest.Messages!, m => m.Role == "assistant" && m.ToolCalls is { Count: > 0 });
        Assert.Equal(toolName, Assert.Single(assistant.ToolCalls!).Function!.Name);
    }

    [Fact(DisplayName = "AI 对话：工具名正常分片下发时保持原名称并执行工具")]
    public async Task Chat_IncrementalNameParts_ExecutesTool()
    {
        const String toolName = "get_system_info";
        var client = new ScriptedChatClient();
        client.EnqueueStream(
            ToolDelta("call_1", 0, "get_", "{\"v\":"),
            ToolDelta("call_1", 0, "system_", "1}"),
            ToolDelta("call_1", 0, "info", ""));
        client.EnqueueStream(ContentDelta("分析完成"));
        var provider = new RecordingToolProvider(toolName);

        var events = await RunChatAsync(client, provider);

        var call = Assert.Single(provider.Calls);
        Assert.Equal(toolName, call.Name);
        Assert.Equal("{\"v\":1}", call.Arguments);
        Assert.Equal(toolName, Assert.Single(events, e => e.Type == "tool_call_done").Name);
    }

    [Fact(DisplayName = "AI 对话：先短前缀再重复完整工具名时只补全后缀且不重复执行")]
    public async Task Chat_ShortPrefixThenFullName_DoesNotDuplicate()
    {
        const String toolName = "get_system_info";
        var client = new ScriptedChatClient();
        client.EnqueueStream(
            ToolDelta("call_1", 0, "get_", "{\"v\":"),
            ToolDelta("call_1", 0, toolName, "1}"),
            ToolDelta("call_1", 0, toolName, ""));
        client.EnqueueStream(ContentDelta("分析完成"));
        var provider = new RecordingToolProvider(toolName);

        var events = await RunChatAsync(client, provider);

        var call = Assert.Single(provider.Calls);
        Assert.Equal(toolName, call.Name);
        Assert.Equal("{\"v\":1}", call.Arguments);
        Assert.Equal(toolName, Assert.Single(events, e => e.Type == "tool_call_done").Name);
    }

    [Fact(DisplayName = "AI 对话：并行工具调用各自重复完整工具名时仍分别执行")]
    public async Task Chat_ParallelToolCalls_RepeatedNames_EachExecuteOnce()
    {
        const String firstTool = "get_system_info";
        const String secondTool = "get_page_context";
        var client = new ScriptedChatClient();
        client.EnqueueStream(
            ToolDeltas(
                ("call_a", 0, firstTool, "{\"v\":"),
                ("call_b", 1, secondTool, "{\"p\":")),
            ToolDeltas(
                ("call_a", 0, firstTool, "1}"),
                ("call_b", 1, secondTool, "2}")));
        client.EnqueueStream(ContentDelta("分析完成"));
        var provider = new RecordingToolProvider(firstTool, secondTool);

        await RunChatAsync(client, provider);

        Assert.Equal(2, provider.Calls.Count);
        Assert.Equal("{\"v\":1}", Assert.Single(provider.Calls, c => c.Name == firstTool).Arguments);
        Assert.Equal("{\"p\":2}", Assert.Single(provider.Calls, c => c.Name == secondTool).Arguments);
    }

    private static async Task<List<ChatStreamEvent>> RunChatAsync(ScriptedChatClient client, RecordingToolProvider provider)
    {
        var service = new AiChatService(client, new ChatSessionService());
        var events = new List<ChatStreamEvent>();
        await foreach (var ev in service.ChatAsync(new AiChatRequest { Message = "检查页面和系统状态" }, "system prompt", [provider]))
            events.Add(ev);
        return events;
    }

    private static IChatResponse ToolDelta(String id, Int32 index, String name, String arguments)
        => ToolDeltas((id, index, name, arguments));

    private static IChatResponse ToolDeltas(params (String Id, Int32 Index, String Name, String Arguments)[] deltas)
        => new ChatCompletionResponse
        {
            Id = "chatcmpl-ai-test",
            Object = "chat.completion.chunk",
            Created = 1700000000,
            Model = "test-model",
            Choices =
            [
                new CompletionChoice
                {
                    Index = 0,
                    Delta = new ChatMessage
                    {
                        Role = "assistant",
                        ToolCalls = deltas.Select(delta => new ToolCall
                        {
                            Id = delta.Id,
                            Index = delta.Index,
                            Type = "function",
                            Function = new FunctionCall { Name = delta.Name, Arguments = delta.Arguments },
                        }).ToList(),
                    },
                },
            ],
        };

    private static IChatResponse ContentDelta(String content)
        => new ChatCompletionResponse
        {
            Id = "chatcmpl-ai-test",
            Object = "chat.completion.chunk",
            Created = 1700000000,
            Model = "test-model",
            Choices =
            [
                new CompletionChoice
                {
                    Index = 0,
                    Delta = new ChatMessage { Role = "assistant", Content = content },
                    FinishReason = "stop",
                },
            ],
        };

    /// <summary>按轮次返回预设流式响应的测试客户端，同时保存每轮请求快照</summary>
    private sealed class ScriptedChatClient : IChatClient
    {
        private readonly Queue<IChatResponse[]> _rounds = new();

        public List<IChatRequest> Requests { get; } = [];

        public void EnqueueStream(params IChatResponse[] chunks) => _rounds.Enqueue(chunks);

        public Task<IChatResponse> GetResponseAsync(IChatRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("本用例只验证流式对话");

        public async IAsyncEnumerable<IChatResponse> GetStreamingResponseAsync(IChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            if (!_rounds.TryDequeue(out var chunks)) throw new InvalidOperationException("测试客户端没有更多预设响应");

            foreach (var chunk in chunks)
            {
                await Task.Yield();
                yield return chunk;
            }
        }

        public void Dispose() { }
    }

    /// <summary>记录工具实际调用名称与参数</summary>
    private sealed class RecordingToolProvider(params String[] toolNames) : IToolProvider
    {
        public List<(String Name, String? Arguments)> Calls { get; } = [];

        public IList<ChatTool> GetTools(ISet<String>? filterNames = null) =>
            toolNames.Select(name => new ChatTool
            {
                Function = new FunctionDefinition { Name = name, Description = "测试工具" },
            }).ToList();

        public Task<IToolResult> CallToolAsync(String toolName, String? arguments, ToolCallContext? context = null, CancellationToken cancellationToken = default)
        {
            Calls.Add((toolName, arguments));
            return Task.FromResult<IToolResult>(new ToolResult("tool-ok"));
        }
    }
}
