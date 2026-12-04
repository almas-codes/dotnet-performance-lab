# Latest Benchmark Results

Generated: 2026-12-04T18:04:04.3526063Z

| Benchmark | Method | Parameters | Mean (ns) | Allocated (B/op) | StdDev (ns) |
|---|---|---|---:|---:|---:|
| `ChannelVsConcurrentQueueBenchmark` | 'Channel (unbounded)' |  | 540,981.92 | 133,936 | 34,185.66 |
| `ChannelVsConcurrentQueueBenchmark` | ConcurrentQueue |  | 116,706.46 | 133,184 | 2,833.79 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=10 | 3.35 | 0 | 2.23 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=100 | 6.15 | 0 | 0.69 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=1000 | 3.27 | 0 | 0.30 |
| `ListVsDictionaryLookupBenchmark` | Dictionary.TryGetValue | ItemCount=100000 | 6.42 | 0 | 1.15 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=10 | 9.80 | 0 | 1.03 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=100 | 29.96 | 0 | 3.28 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=1000 | 431.96 | 0 | 18.24 |
| `ListVsDictionaryLookupBenchmark` | List.FirstOrDefault | ItemCount=100000 | 69,297.14 | 0 | 8,635.47 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Deserialize (reflection)' |  | 768.86 | 368 | 152.88 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Deserialize (source generated)' |  | 847.02 | 368 | 236.40 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Serialize (reflection)' |  | 398.34 | 168 | 52.68 |
| `ReflectionVsSourceGeneratedJsonBenchmark` | 'Serialize (source generated)' |  | 238.35 | 168 | 12.85 |
