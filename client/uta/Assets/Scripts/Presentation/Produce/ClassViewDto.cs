using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    public sealed class ClassViewDto
    {
        public ClassViewDto(string header, IReadOnlyList<ClassOptionRowViewDto> options)
        {
            Header = header;
            Options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public string Header { get; }
        public IReadOnlyList<ClassOptionRowViewDto> Options { get; }
    }
}
