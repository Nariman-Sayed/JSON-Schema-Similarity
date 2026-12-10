namespace JsonSchemaSimilarity.Cli;

/// <summary>A pair of positions in the fingerprinted file list, left before right.</summary>
public readonly record struct CandidatePair(int LeftIndex, int RightIndex);

// The pipeline asks a candidate selector which fingerprint pairs to compare.
// The AllPairs implementation below returns every pair i<j, so all N(N-1)/2
// pairs of N fingerprinted files are compared. A candidate generation step
// (for example banding over MinHash signatures) can replace this selector
// later without changing the rest of the pipeline.
public interface ICandidateSelector
{
    IEnumerable<CandidatePair> SelectCandidates(int fingerprintedCount);
}

public sealed class AllPairsCandidateSelector : ICandidateSelector
{
    public IEnumerable<CandidatePair> SelectCandidates(int fingerprintedCount)
    {
        for (int left = 0; left < fingerprintedCount; left++)
        {
            for (int right = left + 1; right < fingerprintedCount; right++)
            {
                yield return new CandidatePair(left, right);
            }
        }
    }
}
