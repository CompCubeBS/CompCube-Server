using Amazon.S3;
using ReplayDecoder;

namespace CompCube_Server.Services;

public class ReplayStorageService
{
    private readonly IAmazonS3 _s3;
    
    private const string ReplayBucketName = "replays";

    public ReplayStorageService(IAmazonS3 s3)
    {
        _s3 = s3;

        _ = CreateReplayBucket();
    }
    
    private async Task CreateReplayBucket()
    {
        await _s3.PutBucketAsync(ReplayBucketName);
    }

    public async Task PutReplay(Replay replay, string scoreGuid)
    {
        
    }

    public async Task<Replay> GetReplay(string scoreGuid)
    {
        
    }
}