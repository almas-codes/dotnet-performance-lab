# Latest Benchmark Results

Generated: 2026-12-04T18:39:50.3922557Z

| Benchmark | Method | Parameters | Mean (ns) | Allocated (B/op) | StdDev (ns) |
|---|---|---|---:|---:|---:|
| `ChannelVsConcurrentQueueBenchmark` | 'Channel (unbounded)' |  | 609,905.05 | 133,936 | 15,819.46 |
| `ChannelVsConcurrentQueueBenchmark` | ConcurrentQueue |  | 90,183.82 | 133,144 | 4,529.72 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=10 | 6.20 | 0 | 0.24 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=100 | 7.42 | 0 | 0.32 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=1000 | 8.05 | 0 | 1.07 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=100000 | 7.90 | 0 | 0.46 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=10 | 10.13 | 0 | 1.22 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=100 | 47.18 | 0 | 1.44 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=1000 | 432.18 | 0 | 29.06 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=100000 | 92,351.62 | 0 | 3,508.41 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Deserialize (reflection)' |  | 1,010.01 | 368 | 85.05 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Deserialize (source generated)' |  | 909.66 | 368 | 192.95 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Serialize (reflection)' |  | 717.83 | 168 | 77.44 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Serialize (source generated)' |  | 441.13 | 168 | 13.04 |
