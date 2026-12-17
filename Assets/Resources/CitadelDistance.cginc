// Beyond the last approach, the ground and everything rooted on it follow one
// continuous curve. The terrain crest occludes the recycle point with normal depth.
inline float BankDrop(float worldZ)
{
    float d = max(0, worldZ - 7);
    return d * d * 0.0068;
}
