#nullable enable
using System.Reflection;

namespace Content.IntegrationTests._Maid;

public static class MaidTestAssemblies
{
    public static readonly Assembly[] Shared =
    [
        typeof(global::Content.Maid.Common.MaidCommon).Assembly,
        typeof(global::Content.Maid.Shared.Entry.EntryPoint).Assembly,
#if MAID_PRIVATE
        typeof(global::Content.MaidPrivate.Shared.Entry.EntryPoint).Assembly,
#endif
    ];

    public static readonly Assembly[] Dev =
    [
        typeof(global::Content.Maid.Dev.EntryPoint).Assembly,
    ];

    public static readonly Assembly[] Client =
    [
        typeof(global::Content.Maid.Client.Entry.EntryPoint).Assembly,
#if MAID_PRIVATE
        typeof(global::Content.MaidPrivate.Client.Entry.EntryPoint).Assembly,
#endif
    ];

    public static readonly Assembly[] Server =
    [
        typeof(global::Content.Maid.Server.Entry.EntryPoint).Assembly,
#if MAID_PRIVATE
        typeof(global::Content.MaidPrivate.Server.Entry.EntryPoint).Assembly,
#endif
    ];
}
