using Amazon.S3;
using Amazon.S3.Model;
using ReplayDecoder;

namespace CompCube_Server.Services;

public class ReplayStorageService
{
    private readonly IAmazonS3 _s3;
    
    private const string ReplayBucketName = "replays";
    
    private static readonly AsyncReplayDecoder ReplayDecoder = new();

    public ReplayStorageService(IAmazonS3 s3)
    {
        _s3 = s3;

        _ = CreateReplayBucket();
    }
    
    private async Task CreateReplayBucket()
    {
        await _s3.PutBucketAsync(ReplayBucketName);
    }

    public async Task PutReplay(Replay replay, ReplayInfo replayInfo, string scoreGuid)
    {
        var output = new MemoryStream();
        
        var binaryWriter = new BinaryWriter(output);
        
        ReplayEncoder.Encode(replay, binaryWriter);

        var request = new PutObjectRequest()
        {
            BucketName = ReplayBucketName,
            Key = scoreGuid,
            InputStream = output,
        };
    }

    public async Task<(ReplayInfo, Task<Replay>)?> GetReplay(string scoreGuid)
    {
        var objRequest = new GetObjectRequest
        {
            BucketName = ReplayBucketName,
            Key = scoreGuid
        };
        
        var response = await _s3.GetObjectAsync(objRequest);

        if (response.HttpStatusCode != System.Net.HttpStatusCode.OK)
            return null;

        await using var stream = response.ResponseStream;
        
        var replay = await ReplayDecoder.StartDecodingStream(stream);

        if (replay.Item1 is null || replay.Item2 is null || await replay.Item2 is null)
            return null;

        return replay!;
    }
}