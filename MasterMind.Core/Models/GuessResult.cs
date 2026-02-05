using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MasterMind.Core.Models
{
    public struct GuessResult
    {
        public int Exact { get; }
        public int Partial { get; }

        public GuessResult(int exact, int partial)
        {
            Exact = exact;
            Partial = partial;
        }
    }
}

