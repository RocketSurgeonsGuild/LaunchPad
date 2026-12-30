//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.InheritFromGenerator/Sample.Requests.Edit.Request.GenericInheritFrom.78f65dd7.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
using global::System.Globalization;
using global::System;
using global::System.Linq;
using global::System.Text;
using global::Sample.Extensions;
using static global::System.Math;

namespace Sample.Requests
{
    static partial class Edit
    {
        [global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public partial class Request
        {
            /// <summary>The kind, a <see cref="global::Sample.Contracts.Rockets{TKey}.Kind" /> such as <see cref="global::Sample.Contracts.Rockets{TKey}.Kind.First" />, never of <see cref="global::System.Text.StringBuilder" />.</summary>
            /// <remarks>See <see cref="Describe(string)" />.</remarks>
            public global::Sample.Contracts.Rockets<int>.Kind Shown { get; set; } = global::Sample.Contracts.Rockets<int>.Kind.Second;
            public string? Item { get; init; }
            // Two on one line.
            public int Count = global::Sample.Contracts.Rockets<int>.Most;
            public int Key { get; set; }
            public global::System.Collections.Generic.List<string?> Names { get; } = new global::System.Collections.Generic.List<string?> { nameof(global::Sample.Contracts.Rockets<int>.Kind), "a" };
            /* The string has lines
               of its own. */
            public string Describe(string item)
            {
                var builder = new global::System.Text.StringBuilder();
            #if !OTHER
                builder.Append(item);
            #endif
                foreach (var name in Names.Select(static z => z?.Shout()))
                {
                    // Each on a line.
                    builder.Append(global::System.Globalization.CultureInfo.InvariantCulture, $@"
      name: {
                        name
                    }
          ").Append("""
                    as
                      it is
                    """);
                }

                return builder.ToString();
            }

            public Request With(global::Sample.Contracts.Rockets<int>.Model<string> value) => new Request
            {
                Id = this.Id,
                Shown = value.Shown,
                Item = value.Item,
                Key = value.Key,
                Count = value.Count
            };
        }
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
