namespace JollySoundFX.Models
{
    public sealed class AudioDocument
    {
        private readonly Stack<float[]> _undo = new();
        private readonly Stack<float[]> _redo = new();
        public float[] Samples { get; private set; } = [];
        public int SelectionStart { get; private set; }
        public int SelectionEnd { get; private set; }
        public bool HasSelection => SelectionEnd > SelectionStart;
        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public void SetSamples(float[] samples)
        {
            Samples = (float[])samples.Clone();
            _undo.Clear();
            _redo.Clear();
            ClearSelection();
        }

        public void Select(int a, int b)
        {
            SelectionStart = Math.Clamp(Math.Min(a, b), 0, Samples.Length);
            SelectionEnd = Math.Clamp(Math.Max(a, b), 0, Samples.Length);
        }

        public void ClearSelection() => Select(0, 0);

        private void Commit(float[] next)
        {
            _undo.Push(Samples);
            if (_undo.Count > 50)
            {
                var retained = _undo.ToArray();
                _undo.Clear();
                for (int i = Math.Min(retained.Length, 50) - 1; i >= 0; i--)
                    _undo.Push(retained[i]);
            }

            _redo.Clear();
            Samples = next;
            ClearSelection();
        }

        public void Undo()
        {
            if (!CanUndo)
                return;

            _redo.Push(Samples);
            Samples = _undo.Pop();
            ClearSelection();
        }

        public void Redo()
        {
            if (!CanRedo)
                return;

            _undo.Push(Samples);
            Samples = _redo.Pop();
            ClearSelection();
        }

        public void Trim()
        {
            if (!HasSelection)
                return;

            Commit(Samples[SelectionStart..SelectionEnd]);
        }

        public void Delete()
        {
            if (!HasSelection)
                return;

            float[] next = new float[Samples.Length - (SelectionEnd - SelectionStart)];
            Array.Copy(Samples, next, SelectionStart);
            Array.Copy(Samples, SelectionEnd, next, SelectionStart, Samples.Length - SelectionEnd);
            Commit(next);
        }

        public void Fade(bool fadeIn)
        {
            var (start, end) = Range();
            if (end <= start)
                return;

            float[] next = (float[])Samples.Clone();
            for (int i = start; i < end; i++)
            {
                float progress = (i - start) / (float)Math.Max(1, end - start - 1);
                next[i] *= fadeIn ? progress : 1f - progress;
            }

            Commit(next);
        }

        public void Normalise()
        {
            var (start, end) = Range();
            if (end <= start)
                return;

            float peak = 0;
            for (int i = start; i < end; i++)
                peak = Math.Max(peak, Math.Abs(Samples[i]));

            if (peak < 0.000001f)
                return;

            float[] next = (float[])Samples.Clone();
            for (int i = start; i < end; i++)
                next[i] = Math.Clamp(next[i] / peak * .98f, -1f, 1f);

            Commit(next);
        }

        public float[] PlaybackSamples() => HasSelection ? Samples[SelectionStart..SelectionEnd] : Samples;

        private (int Start, int End) Range() => HasSelection ? (SelectionStart, SelectionEnd) : (0, Samples.Length);
    }
}