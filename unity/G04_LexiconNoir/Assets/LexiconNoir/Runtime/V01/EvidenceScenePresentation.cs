using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    // Presentation only: IDs, discovery rules and the full-resolution dossier sprites stay unchanged.
    // Per-item scales/angles follow the authored illustration type. 16x16 alpha masks were
    // sampled from the current atlas at alpha >= 96; no readable texture copy is kept at runtime.
    public sealed class EvidenceSceneStyle
    {
        public readonly float width, angle;
        public readonly bool flat;
        public readonly ushort[] silhouette = new ushort[16];
        public EvidenceSceneStyle(float width, float angle, bool flat, string mask)
        {
            this.width = width; this.angle = angle; this.flat = flat;
            for (int row = 0; row < 16; row++)
                silhouette[row] = Convert.ToUInt16(mask.Substring(row * 4, 4), 16);
        }
    }

    public static class EvidenceScenePresentation
    {
        static readonly Dictionary<string, EvidenceSceneStyle> Styles = new Dictionary<string, EvidenceSceneStyle>(StringComparer.Ordinal)
        {
            { "LN-01-A-E1", new EvidenceSceneStyle(74, -3, false, "0000000000000e001ff81ff81ff83ffc3ffc3ffc3ffc3ffc0ff800e000000000") },
            { "LN-01-A-E2", new EvidenceSceneStyle(69, -2, true, "0000000000003e383ffe3ffe3ffe3ffe3ffe3ffe7ffe7ffe03c6018000000000") },
            { "LN-01-A-E3", new EvidenceSceneStyle(69, 0, true, "00000000000000003ff83ffc3ffc3ffc3ffc3ffc3ffc3ffc3ff8000000000000") },
            { "LN-02-A-E1", new EvidenceSceneStyle(63, 1, true, "0000000000000ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-02-A-E2", new EvidenceSceneStyle(60, 2, true, "0000000007000ff80ff80ff80ff81ff81ff81ff81ff01ff01ff000f000000000") },
            { "LN-02-A-E3", new EvidenceSceneStyle(49, -3, true, "000000000000000038003ff03ffe3ffc3ffc7ffc07fc007c0000000000000000") },
            { "LN-02-A-E4", new EvidenceSceneStyle(48, 3, true, "00000000000000000fe01ff81ff83ff83ff81ff81ff803f80000000000000000") },
            { "LN-03-A-E1", new EvidenceSceneStyle(65, -1, false, "0000000000001c001ff81ffc1ffc1ffc3ff83ff83ff83ff801f8000000000000") },
            { "LN-03-A-E2", new EvidenceSceneStyle(69, -1, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-03-A-E3", new EvidenceSceneStyle(64, 4, true, "000000000000000007fc7ffc7ffe7ffe3ffe3ffe3ffe3ffc3000000000000000") },
            { "LN-03-A-E4", new EvidenceSceneStyle(52, 3, true, "0000000000001c001fe01ff83ffc3ffc3ffe3ffe1ffe00f00000000000000000") },
            { "LN-04-A-E1", new EvidenceSceneStyle(63, 3, false, "0000000001c003e00220032003e007f007f007f007f007f003e0000000000000") },
            { "LN-04-A-E2", new EvidenceSceneStyle(50, -2, false, "00000000000000000000000007c01fe01ff81ff81ff807f001c0000000000000") },
            { "LN-04-A-E3", new EvidenceSceneStyle(49, 3, true, "00000000000000003f003ffc3ffc3ffc3ffc3ffc07fc00000000000000000000") },
            { "LN-05-A-E1", new EvidenceSceneStyle(74, 3, false, "0000000000c000c001e003e007f00ff03ff83ffc1ffc1ff80ff0010000000000") },
            { "LN-05-A-E2", new EvidenceSceneStyle(60, -3, true, "00000000000000001ff81ffc1ffc1ffc1ffc3ff83ff83ff80078000000000000") },
            { "LN-05-A-E3", new EvidenceSceneStyle(52, 0, true, "000000000000000038003ff03ffe3ffc3ffc7ffc07fc007c0000000000000000") },
            { "LN-06-A-E1", new EvidenceSceneStyle(62, 5, false, "00000000000007c007e007f00ff80ff81ff81ff81ff83ff81ff8000000000000") },
            { "LN-06-A-E2", new EvidenceSceneStyle(52, 4, true, "00000000000000001f801ff01ff83ffc3ffe3ffe1ffe00f00000000000000000") },
            { "LN-06-A-E3", new EvidenceSceneStyle(48, 5, true, "0000000000000000000000fc3ffc3ff83ffc3ffc3ffc38000000000000000000") },
            { "LN-07-A-E1", new EvidenceSceneStyle(60, 5, true, "00000000000000003ff03ffe3ffe3ffc3ffc3ffc3ffc3ffc001c000000000000") },
            { "LN-07-A-E2", new EvidenceSceneStyle(50, -4, true, "00000000000000003c003fe03ffe7ffe7ffe7ffc07fc003c0000000000000000") },
            { "LN-07-A-E3", new EvidenceSceneStyle(70, -3, true, "0000000000003e7c3ffe3ffe3ffe3ffe3ffe3ffe3ffe3ffe03c6018000000000") },
            { "LN-08-A-E1", new EvidenceSceneStyle(59, 0, false, "00000000000000f01ff83ff83ff81ff81ff81ff81ff81ff81f80000000000000") },
            { "LN-08-A-E2", new EvidenceSceneStyle(52, 1, true, "000000000000000007f83ffc3ffe3ffe3ffc1ff81ff01f000000000000000000") },
            { "LN-08-A-E3", new EvidenceSceneStyle(63, 3, true, "0000000006000ffc0ffc0ff81ff81ff81ff81ff81ff81ff81ff000f000000000") },
            { "LN-09-A-E1", new EvidenceSceneStyle(64, -5, false, "00000000000000000f801ff01ff81ff81ff81ff807f801f00000000000000000") },
            { "LN-09-A-E2", new EvidenceSceneStyle(47, 4, true, "000000000000000007f83ff83ffe3ffe1ffe1ff81ff01e000000000000000000") },
            { "LN-09-A-E3", new EvidenceSceneStyle(60, 3, true, "0000000004000ff80ff81ff81ff81ff81ff81ff81ff81ff81ff8007800000000") },
            { "LN-10-A-E1", new EvidenceSceneStyle(63, -2, false, "00000000010007e00ef00ff00ff81ff81ff81ff83ff83ff81ff0000000000000") },
            { "LN-10-A-E2", new EvidenceSceneStyle(47, 0, true, "000000000000000018003ff03ffc3ffc3ffc3ff807f800180000000000000000") },
            { "LN-10-A-E3", new EvidenceSceneStyle(70, -1, true, "0000000000003e7c7ffe7ffe7ffe7ffe7ffe7ffe7ffe7ffe03c2018000000000") },
            { "LN-11-A-E1", new EvidenceSceneStyle(61, 2, false, "000000000c003f0033c027e03ff01ff80ff80ff80ff80ff807f0008000000000") },
            { "LN-11-A-E2", new EvidenceSceneStyle(52, -4, true, "00000000000001f03ff83ffe3ffe3ffe1ffe1ff81ff01e000000000000000000") },
            { "LN-11-A-E3", new EvidenceSceneStyle(75, 5, true, "0000000000003efc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03c0018000000000") },
            { "LN-12-A-E1", new EvidenceSceneStyle(70, -1, false, "00000000000000000e000ffc1ffc1ffc3ffc1ff81ff81ff80ff0000000000000") },
            { "LN-12-A-E2", new EvidenceSceneStyle(60, -2, true, "00000000000001f83ff87ffc3ffc3ffc3ffc3ffc3ffc3ffc3fc0000000000000") },
            { "LN-12-A-E3", new EvidenceSceneStyle(73, 1, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-13-A-E1", new EvidenceSceneStyle(60, 3, false, "00000000000000000f001ff03ffc3ffc2ffc3bfc0ff803e000e0000000000000") },
            { "LN-13-A-E2", new EvidenceSceneStyle(61, 5, true, "0000000000000ff00ffc0ffc1ff81ff81ff81ff81ff83ff03ff000f000000000") },
            { "LN-13-A-E3", new EvidenceSceneStyle(74, 0, true, "0000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03c4018000000000") },
            { "LN-14-A-E1", new EvidenceSceneStyle(60, -2, false, "000000000000060007c007f017f03ff83ff83ffc7ffc3ffc07c0038000000000") },
            { "LN-14-A-E2", new EvidenceSceneStyle(62, 1, false, "00000000000003800ff01ff83ffc3ffc3ffc3ffc3ff81ff80798000000000000") },
            { "LN-14-A-E3", new EvidenceSceneStyle(59, 5, true, "0000000000000ff80ff80ff81ff81ff81ff81ff81ff81ff81ff8003000000000") },
            { "LN-15-A-E1", new EvidenceSceneStyle(50, 3, true, "0000000000000f800ff81ffc1ffc1ffc1ff83ff83ffc07fc03f8003800000000") },
            { "LN-15-A-E2", new EvidenceSceneStyle(64, -4, true, "0000000000001f801ffc1ffc1ffc3ffc3ffc3ffc3ff81ff800f8000000000000") },
            { "LN-15-A-E3", new EvidenceSceneStyle(60, 2, false, "00000c001e0033c033c037f03ff00ff80ff80ff80ff00ff007e001c000000000") },
            { "LN-16-A-E1", new EvidenceSceneStyle(59, 0, false, "000000000000000007e00ff01ff81ff81ffc1ff81ff81ff80ff0000000000000") },
            { "LN-16-A-E2", new EvidenceSceneStyle(59, 2, true, "0000000000000fc00ffc1ffc1ffc1ff81ff81ff81ff81ff800f8000000000000") },
            { "LN-16-A-E3", new EvidenceSceneStyle(71, 0, true, "00000000000000783ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03c0008000000000") },
            { "LN-17-A-E1", new EvidenceSceneStyle(59, -3, false, "0000000000000ff00ff00ff00ff00ff00ff00ff00ff00ff00ff003e000000000") },
            { "LN-17-A-E2", new EvidenceSceneStyle(52, 2, true, "000000000000000001f03ff83ffe1ffe1ffe1ff81ff01f000000000000000000") },
            { "LN-17-A-E3", new EvidenceSceneStyle(62, -1, true, "0000000007800ffc0ffc0ffc1ff81ff81ff81ff81ff81ff81ff800f000000000") },
            { "LN-18-A-E1", new EvidenceSceneStyle(63, 1, true, "000000000000001803fc7ffc7ffc7ffc7ffc3ffe3ffe3ff03e00000000000000") },
            { "LN-18-A-E2", new EvidenceSceneStyle(60, 1, false, "0000000000001c383ffc3ffc3ffc3ff03ff83ffc1ffc1ff81f00000000000000") },
            { "LN-18-A-E3", new EvidenceSceneStyle(52, -4, true, "00000000000000003c003ffc3ffc3ffc3ffc3ffc07fc00000000000000000000") },
            { "LN-19-A-E1", new EvidenceSceneStyle(69, -5, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80f98000000000000") },
            { "LN-19-A-E2", new EvidenceSceneStyle(62, 1, true, "0000000003f01ff01ff01ff01ff01ff81ff81ff81ff80ff80ff80f0000000000") },
            { "LN-19-A-E3", new EvidenceSceneStyle(71, -3, true, "00000000000000003ffc7ffc7ffc3ffc3ffc3ffc3ffc3ffc03c0008000000000") },
            { "LN-20-A-E1", new EvidenceSceneStyle(73, -5, false, "000000000000000003801fe03ff83ffc3ffc3ffc3ffc0ffc03f0008000000000") },
            { "LN-20-A-E2", new EvidenceSceneStyle(48, -1, true, "00000000000000001e001ff81ffc3ffc3ffc3ffc07fc00780000000000000000") },
            { "LN-20-A-E3", new EvidenceSceneStyle(62, -4, true, "0000000000000ff80ff80ff80ff80ff80ff80ff01ff01ff01ff0007000000000") },
            { "LN-21-A-E1", new EvidenceSceneStyle(60, 5, false, "00000000000003800ff01ff83ff83ffc3ffc3ffc3ff81ff80798000000000000") },
            { "LN-21-A-E2", new EvidenceSceneStyle(64, -3, true, "000000000000001007f03ff83ff81ff83ff83ff83ff81ff81f00000000000000") },
            { "LN-21-A-E3", new EvidenceSceneStyle(60, -3, true, "0000000004000ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8007800000000") },
            { "LN-22-A-E1", new EvidenceSceneStyle(59, -2, false, "00000000000000003ffc7ffc7ffc7ffc7ffc7ffc3ffc3ffc0000000000000000") },
            { "LN-22-A-E2", new EvidenceSceneStyle(51, -2, true, "00000000000000003e007f801fc00ff03ff83ffc3ffc18380000000000000000") },
            { "LN-22-A-E3", new EvidenceSceneStyle(64, -3, true, "0000000007f00ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8007800000000") },
            { "LN-23-A-E1", new EvidenceSceneStyle(63, -3, true, "0000000000000ff01ff01ff01ff01ff81ff81ff80ff80ff80ff80f0000000000") },
            { "LN-23-A-E2", new EvidenceSceneStyle(61, -2, true, "0000000000001c001ffc1ffc1ffc1ffc3ffc3ffc3ff83ff80078000000000000") },
            { "LN-23-A-E3", new EvidenceSceneStyle(61, 2, true, "00000000000038003ff83ffe3ffe7ffe7ffe7ffc7ffc0ffc001c000000000000") },
            { "LN-24-A-E1", new EvidenceSceneStyle(74, 4, true, "00000000000000f03ff83ff83ff83ff83ffc3ffc1ffc1ffc1f80000000000000") },
            { "LN-24-A-E2", new EvidenceSceneStyle(62, 5, true, "0000000000003f003ffe3ffe3ffe7ffc7ffc7ffc7ffc7ffc07fc000000000000") },
            { "LN-24-A-E3", new EvidenceSceneStyle(73, -1, true, "0000000000003f7e3ffe3ffe3ffe3ffe3ffe3ffe7ffe7ffe03c6018000000000") },
            { "LN-25-A-E1", new EvidenceSceneStyle(59, 2, false, "000000000000000007001fe01ff01ff83ff83ffc3ff80ff007e0000000000000") },
            { "LN-25-A-E2", new EvidenceSceneStyle(60, -4, true, "000000000ff00ff01ff01ff01ff01ff01ff00ff80ff80ff80ff80f0000000000") },
            { "LN-25-A-E3", new EvidenceSceneStyle(69, 1, true, "00000000000000387ffe7ffe7ffe3ffe3ffe3ffe3ffe3ffe03c0008000000000") },
            { "LN-26-A-E1", new EvidenceSceneStyle(50, 3, false, "00000000000000001e001fc03ffc3ffc3ffc3ffc1ff801f80078000000000000") },
            { "LN-26-A-E2", new EvidenceSceneStyle(50, -2, true, "00000000000000000c007f007fc00fe03ff83ffc3ffc3c380000000000000000") },
            { "LN-26-A-E3", new EvidenceSceneStyle(65, -4, true, "0000000001f00ff01ff81ff81ff81ff81ff81ff81ff81ff81ff81e0000000000") },
            { "LN-27-A-E1", new EvidenceSceneStyle(62, -3, false, "000000000e000f7007f00fe00ff007e00fe00fe007e007e007e0000000000000") },
            { "LN-27-A-E2", new EvidenceSceneStyle(47, 1, true, "0000000000001c001fe01ff83ffc3ffc3ffe3ffe1ffe00f00000000000000000") },
            { "LN-27-A-E3", new EvidenceSceneStyle(61, 0, true, "0000000000f00ff01ff01ff01ff01ff01ff81ff81ff80ff80ff80e0000000000") },
            { "LN-28-A-E1", new EvidenceSceneStyle(50, 3, false, "00000000000000000c3c1ffc1ffc0ffc007c007c003800000000000000000000") },
            { "LN-28-A-E2", new EvidenceSceneStyle(71, -1, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-28-A-E3", new EvidenceSceneStyle(63, -2, true, "0000000007800ff80ff80ff80ff80ff80ff81ff01ff01ff01ff000f000000000") },
            { "LN-29-A-E1", new EvidenceSceneStyle(62, 4, false, "00000000000000e001f001f801f801f800f000e005e007e007c0000000000000") },
            { "LN-29-A-E2", new EvidenceSceneStyle(53, 4, true, "00000000000000f01ff83ffc3ffe3ffe1ffe1ff81ff01e000000000000000000") },
            { "LN-29-A-E3", new EvidenceSceneStyle(59, -1, true, "0000000007800ff80ff80ff80ff80ff80ff81ff01ff01ff01ff000f000000000") },
            { "LN-30-A-E1", new EvidenceSceneStyle(60, 3, false, "0000000000001f001ffc1ffc1ffc1ffc3ffc3ff83ff83ff801f8000000000000") },
            { "LN-30-A-E2", new EvidenceSceneStyle(62, 3, true, "00000000000007f00ffc0ff80ff81ff81ff81ff81ff81ff81ff000f000000000") },
            { "LN-30-A-E3", new EvidenceSceneStyle(75, 1, true, "0000000000003f7c3ffe3ffe3ffe3ffe3ffe3ffe3ffe3ffe03c6018000000000") },
            { "LN-31-A-E1", new EvidenceSceneStyle(71, 1, false, "00000000000000000fc00ff81ff81ff81ff81ff81ff81ff007e0000000000000") },
            { "LN-31-A-E2", new EvidenceSceneStyle(53, -4, true, "0000000000001e001fe01ff81ffc3ffc3ffe3ffe0ffe00f00000000000000000") },
            { "LN-31-A-E3", new EvidenceSceneStyle(62, 1, true, "0000000000000ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8007800000000") },
            { "LN-32-A-E1", new EvidenceSceneStyle(52, 2, true, "00000000000000001ff01ffc1ffc1ffc3ffc3ffc3ff80ff80000000000000000") },
            { "LN-32-A-E2", new EvidenceSceneStyle(71, 2, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-32-A-E3", new EvidenceSceneStyle(62, 1, true, "0000000007e00ffc0ffc0ff81ff81ff81ff81ff81ff81ff81ff000f000000000") },
            { "LN-33-A-E1", new EvidenceSceneStyle(62, 5, true, "00000000000007fc1ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0008000000000000") },
            { "LN-33-A-E2", new EvidenceSceneStyle(63, 2, true, "0000000000300ff01ff01ff81ff81ff81ff81ff81ff80ff80ff80f0000000000") },
            { "LN-33-A-E3", new EvidenceSceneStyle(47, 0, true, "00000000000000003e003ffc3ffc3ffc3ffc3ffc07fc003c0000000000000000") },
            { "LN-34-A-E1", new EvidenceSceneStyle(62, -2, true, "000000000000000001fc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3800000000000000") },
            { "LN-34-A-E2", new EvidenceSceneStyle(49, -2, false, "00000000038007fe07fe0ffe0ffc0ffc0ffc0ffc1ffc1ff81ff801f800000000") },
            { "LN-34-A-E3", new EvidenceSceneStyle(62, -1, true, "000000000000001c3ffc7ffc3ffc3ffe3ffe3ffe3ffe3ff81000000000000000") },
            { "LN-35-A-E1", new EvidenceSceneStyle(49, 5, false, "000000000000003c007c1ffc1ffc3ffc1e7c0038000000000000000000000000") },
            { "LN-35-A-E2", new EvidenceSceneStyle(60, -3, true, "00000000030007f80ff80ff80ff80ff80ff81ff01ff01ff01ff000f000000000") },
            { "LN-35-A-E3", new EvidenceSceneStyle(75, 2, true, "0000000000003e7c3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffe03c0018000000000") },
            { "LN-36-A-E1", new EvidenceSceneStyle(63, 0, false, "00000000000000e000e00cc00ec00fc007c003f801f801f001c0018000000000") },
            { "LN-36-A-E2", new EvidenceSceneStyle(59, 0, false, "000000000000060007c007e017f03ff03ff83ff87ffc3ff807c0038000000000") },
            { "LN-36-A-E3", new EvidenceSceneStyle(72, -2, true, "0000000000001c003ffe3ffe3ffe3ffe3ffe3ffe3ffe3ffe03c4018000000000") },
            { "LN-37-A-E1", new EvidenceSceneStyle(53, -1, false, "0000000000000000000003800fe01ff81ff81ff81ff80ff003c0000000000000") },
            { "LN-37-A-E2", new EvidenceSceneStyle(48, -2, true, "00000000000008000f801ff01ff81ffc1ffc3ffe0ffe00f00000000000000000") },
            { "LN-37-A-E3", new EvidenceSceneStyle(64, 0, true, "0000000000000ff01ff01ff01ff01ff01ff00ff80ff80ff80ff80e0000000000") },
            { "LN-38-A-E1", new EvidenceSceneStyle(62, -4, true, "0000000000000ffc3ffc7ffc7ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-38-A-E2", new EvidenceSceneStyle(47, 4, true, "0000000000000c001ff83ff83ff83ff83ff83ff81ff802000000000000000000") },
            { "LN-38-A-E3", new EvidenceSceneStyle(71, 0, true, "000000001ff83ff83ff83ff83ff83ff83ff81ff81ff81ff81ff81ff808000000") },
            { "LN-39-A-E1", new EvidenceSceneStyle(72, -2, true, "000000000000000031f83ff83ff83ff81ff81ff81ffc1ffc1f80000000000000") },
            { "LN-39-A-E2", new EvidenceSceneStyle(64, -5, true, "0000000000001fc01ffc1ffc1ffc1ffc3ffc3ffc3ff81ff800f8000000000000") },
            { "LN-39-A-E3", new EvidenceSceneStyle(51, -4, true, "0000000000001e001fe01ff81ffc3ffc3ffe3ffe0ffe00f00000000000000000") },
            { "LN-40-A-E1", new EvidenceSceneStyle(74, -3, false, "0000380038000f80018007c007e00ff00ff00ff00ff00ff00ff003c000000000") },
            { "LN-40-A-E2", new EvidenceSceneStyle(71, 1, false, "00000000000000000ff00ffc1ffc1ff81ff81ff81ff81ff80ff0006000000000") },
            { "LN-40-A-E3", new EvidenceSceneStyle(69, -3, true, "000000801ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff80e000000") },
            { "LN-41-A-E1", new EvidenceSceneStyle(52, 2, true, "00000000000000003f003ffc3ffc7ffc7ffc7ffc07fc00000000000000000000") },
            { "LN-41-A-E2", new EvidenceSceneStyle(73, -5, true, "0000000000003e7c7ffe7ffe7ffe7ffe7ffe7ffe7ffe7ffe03c0018000000000") },
            { "LN-41-A-E3", new EvidenceSceneStyle(49, -3, true, "000000000000000038003fc03ffc3ffe7ffe7ffc07fc007c0000000000000000") },
            { "LN-42-A-E1", new EvidenceSceneStyle(59, -3, false, "000000000e300ff007e00ff00ff00fe00fe007e007e007e007c0000000000000") },
            { "LN-42-A-E2", new EvidenceSceneStyle(59, -1, true, "0000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-42-A-E3", new EvidenceSceneStyle(64, 2, true, "0000000000000ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8000000000000") },
            { "LN-43-A-E1", new EvidenceSceneStyle(62, -2, false, "000000000000000000f807f81ff81ff83ff83ff03ff01ff01c00000000000000") },
            { "LN-43-A-E2", new EvidenceSceneStyle(59, -5, true, "0000000000300ff01ff01ff01ff01ff81ff81ff81ff81ff80ff80f0000000000") },
            { "LN-43-A-E3", new EvidenceSceneStyle(64, -3, true, "0000000007f00ff80ff80ff80ff80ff81ff81ff81ff01ff01ff0007000000000") },
            { "LN-44-A-E1", new EvidenceSceneStyle(60, -2, true, "00000000000000fc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc1fe0000000000000") },
            { "LN-44-A-E2", new EvidenceSceneStyle(65, 4, true, "000000001c003ff03ffe3ffe3ffc3ffc3ffc3ffc7ffc7ffc03fc000000000000") },
            { "LN-44-A-E3", new EvidenceSceneStyle(65, 1, true, "0000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03fc07e0000000000000") },
            { "LN-45-A-E1", new EvidenceSceneStyle(59, 0, false, "00000000000006001f801ff01ff03ff83ffc3ffc3ff80ff007e0000000000000") },
            { "LN-45-A-E2", new EvidenceSceneStyle(61, -4, true, "00000000000000001ffc1ffc1ffc1ffc3ffc3ffc3ff83ff80078000000000000") },
            { "LN-45-A-E3", new EvidenceSceneStyle(71, -3, true, "000000001ff83ff83ff83ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-46-A-E1", new EvidenceSceneStyle(72, -4, false, "000000000000000003c007c007e007e03ff03ffc3ffc3ffc1ffc1fe000000000") },
            { "LN-46-A-E2", new EvidenceSceneStyle(62, -3, false, "00000000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-46-A-E3", new EvidenceSceneStyle(62, 4, true, "0000000007f00ff80ff80ff80ff80ff80ff00ff01ff01ff01ff0007000000000") },
            { "LN-47-A-E1", new EvidenceSceneStyle(62, -4, true, "000000000000000001fc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3800000000000000") },
            { "LN-47-A-E2", new EvidenceSceneStyle(63, 5, true, "0000000000700ff01ff81ff81ff81ff81ff81ff81ff80ff80ff80f0000000000") },
            { "LN-47-A-E3", new EvidenceSceneStyle(49, 2, true, "000000000000000000003fe03ffc3ffc3ffc3ffc07fc00080000000000000000") },
            { "LN-48-A-E1", new EvidenceSceneStyle(72, 1, false, "0000000000000c000ce00ef80ff81ff81ff81ff83ffc0ff800f0000000000000") },
            { "LN-48-A-E2", new EvidenceSceneStyle(61, 3, true, "00000000000000001fe01ffc1ffc1ffc3ffc3ffc3ffc3ff800f8000000000000") },
            { "LN-48-A-E3", new EvidenceSceneStyle(69, -1, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800100000") },
            { "LN-49-A-E1", new EvidenceSceneStyle(53, -4, false, "0000000000000ff00fe00fe007e007e00fe00ff00ff007e007c0000000000000") },
            { "LN-49-A-E2", new EvidenceSceneStyle(60, 0, false, "0000000000003ef83ffc3ffc3ff83ff01ff83ffc1ffc1ff00f00000000000000") },
            { "LN-49-A-E3", new EvidenceSceneStyle(60, 0, true, "000000000ff01ff01ff01ff01ff81ff81ff81ff81ff81ff80ff80f0000000000") },
            { "LN-50-A-E1", new EvidenceSceneStyle(64, 5, false, "0000000000000000000007f03ff83ff83ff83ff01ffc3ffc3ffc07e000000000") },
            { "LN-50-A-E2", new EvidenceSceneStyle(60, -4, true, "00000000000003f03ff83ff83ff83ff81ff81ff81ffc1ff81f00000000000000") },
            { "LN-50-A-E3", new EvidenceSceneStyle(74, -3, true, "00001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff80e000000") },
            { "LN-01-B-E1", new EvidenceSceneStyle(73, -2, false, "0000000000000c001ff81ff81ff83ffc3ffc3ffc3ffc3ffc0ff800e000000000") },
            { "LN-01-B-E2", new EvidenceSceneStyle(71, -2, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800100000") },
            { "LN-01-B-E3", new EvidenceSceneStyle(48, 5, true, "000000000000000030003ff03ffc3ffc3ffc3ffc07fc00380000000000000000") },
            { "LN-01-B-E4", new EvidenceSceneStyle(49, 0, true, "0000000000000f801ff81ff81ff83ff81ff81ff81ff803f80000000000000000") },
            { "LN-02-B-E1", new EvidenceSceneStyle(73, -4, true, "00000000000039f83ff83ff83ff83ff81ff81ffc1ffc1ffc0f80000000000000") },
            { "LN-02-B-E2", new EvidenceSceneStyle(63, -4, true, "00000000000000700ff83ff83ff83ff83ff83ff83ffc3ff81f00000000000000") },
            { "LN-02-B-E3", new EvidenceSceneStyle(60, -4, true, "0000000007000ff80ff81ff81ff81ff81ff81ff81ff01ff03ff000f000000000") },
            { "LN-03-B-E1", new EvidenceSceneStyle(65, -5, false, "0000000000000300033003700770066007e003e0038003700378000000000000") },
            { "LN-03-B-E2", new EvidenceSceneStyle(65, 2, false, "00000000018007e0066007f00ff81ff81ff81ff83ff83ff81ff8000000000000") },
            { "LN-03-B-E3", new EvidenceSceneStyle(60, 3, true, "00000000000010003fc03ffe3ffe3ffe3ffe7ffc7ffc07fc003c000000000000") },
            { "LN-04-B-E1", new EvidenceSceneStyle(62, 3, false, "00000000000001e007f80ffc0ffc0ffc0ffc1ffc3ffc3ffc1ff8000000000000") },
            { "LN-04-B-E2", new EvidenceSceneStyle(61, -4, true, "0000000000003e003ff83ffe3ffe3ffe7ffe7ffc7ffc7ffc03fc000800000000") },
            { "LN-04-B-E3", new EvidenceSceneStyle(61, 5, true, "000000000000001c3ffc7ffc7ffc3ffe3ffe3ffe3ffe3ff83000000000000000") },
            { "LN-05-B-E1", new EvidenceSceneStyle(52, -4, true, "000000000000000030003fe03ffe3ffc3ffc7ffc0ffc007c0000000000000000") },
            { "LN-05-B-E2", new EvidenceSceneStyle(48, -5, true, "00000000000006003f003f800fc01ff01ff81ffc1ffc00380000000000000000") },
            { "LN-05-B-E3", new EvidenceSceneStyle(53, 0, true, "0000000000000000000001fc3ffc3ff83ffc3ffc3ff03c000000000000000000") },
            { "LN-06-B-E1", new EvidenceSceneStyle(73, 0, false, "00000000000003800fe01ff01ffc1ffc3ffc3ffc3ffc0ff803e0008000000000") },
            { "LN-06-B-E2", new EvidenceSceneStyle(59, -2, true, "0000000000003e003ffc3ffc3ffc3ffc7ffc7ffc7ffc7ffc07fc000000000000") },
            { "LN-06-B-E3", new EvidenceSceneStyle(62, -5, true, "0000000007f01ff01ff01ff01ff01ff81ff81ff81ff80ff80ff80f0000000000") },
            { "LN-07-B-E1", new EvidenceSceneStyle(60, 5, false, "00000000000003c00ff01ff83ff83ffc3ffc3ff83ff81ff80798000000000000") },
            { "LN-07-B-E2", new EvidenceSceneStyle(61, 2, true, "0000000000001f801ffc1ffc1ffc1ffc1ffc3ff83ff81ff800f8000000000000") },
            { "LN-07-B-E3", new EvidenceSceneStyle(69, -5, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-08-B-E1", new EvidenceSceneStyle(61, 4, false, "0000000003c00fe00ff00ff01ff81ff81ff83ff83ff83ff81ff8010000000000") },
            { "LN-08-B-E2", new EvidenceSceneStyle(59, 1, false, "00000000000007c00fe00ff00ff81ff81ff83ff83ff83ff81ff8000000000000") },
            { "LN-08-B-E3", new EvidenceSceneStyle(64, -5, true, "0000000007800ff80ff81ff81ff81ff81ff81ff81ff81ff81ff8007000000000") },
            { "LN-09-B-E1", new EvidenceSceneStyle(73, -4, false, "0000380038003f00010007c007e00ff00ff00ff00ff00ff00ff003c000000000") },
            { "LN-09-B-E2", new EvidenceSceneStyle(73, 1, false, "0000000000000fe01ff81ff83ffc3ffc3ffc3ffc3ffc3ffc0ff800e000000000") },
            { "LN-09-B-E3", new EvidenceSceneStyle(73, -5, true, "0000000000003e7c3ffe3ffe3ffe3ffe3ffe3ffe3ffe3ffe03c0018000000000") },
            { "LN-10-B-E1", new EvidenceSceneStyle(64, 4, true, "0000000000f80ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-10-B-E2", new EvidenceSceneStyle(59, -5, true, "0000000000001fc01ffc1ffc1ffc1ffc3ffc3ff83ff81ff800f8000000000000") },
            { "LN-10-B-E3", new EvidenceSceneStyle(65, -2, true, "000000000ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8000000000000") },
            { "LN-11-B-E1", new EvidenceSceneStyle(64, -4, true, "0000000000000ffc7ffe7ffe7ffe7ffe7ffe7ffe7ffe7ffe0000000000000000") },
            { "LN-11-B-E2", new EvidenceSceneStyle(64, -4, true, "000000000ff00ff81ff81ff81ff81ff81ff81ff81ff83ff03ff000f000000000") },
            { "LN-11-B-E3", new EvidenceSceneStyle(64, 0, true, "0000000007f80ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8000000000000") },
            { "LN-12-B-E1", new EvidenceSceneStyle(65, 4, true, "00000000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc000000000000") },
            { "LN-12-B-E2", new EvidenceSceneStyle(48, -2, true, "0000000000000f001ff01ffc1ffc1ffc1ff83ff83ffc0ffc03f8001800000000") },
            { "LN-12-B-E3", new EvidenceSceneStyle(65, -5, true, "00000000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc1ffc07e0000000000000") },
            { "LN-13-B-E1", new EvidenceSceneStyle(51, -4, false, "0000000000000000003803f83ffc3ffc3ffc1ffc1ffc1f801c00000000000000") },
            { "LN-13-B-E2", new EvidenceSceneStyle(49, -5, true, "00000000000008000f801ff81ff81ffc1ffc3ffe0ffe00f00000000000000000") },
            { "LN-13-B-E3", new EvidenceSceneStyle(71, 5, true, "0000000000003efc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03c0008000000000") },
            { "LN-14-B-E1", new EvidenceSceneStyle(51, 1, false, "00000000000003f007fe07fe0ffe0ffc0ffc0ffc1ffc1ffc1ff801f800000000") },
            { "LN-14-B-E2", new EvidenceSceneStyle(64, 4, false, "00000000000000c007f80ffc0ffc0ffe0ffe1ffc3ffc3ffc1ff8000000000000") },
            { "LN-14-B-E3", new EvidenceSceneStyle(62, 0, true, "000000000ff00ff01ff01ff01ff01ff00ff00ff00ff80ff80ff80e0000000000") },
            { "LN-15-B-E1", new EvidenceSceneStyle(62, 2, false, "0000000000000ff00ff00ff00ff00ff00ff00ff00ff00ff00ff007e000000000") },
            { "LN-15-B-E2", new EvidenceSceneStyle(53, 3, false, "0000000000000000000003800fe01ffc1ffc1ffc1ffc0ff803e0000000000000") },
            { "LN-15-B-E3", new EvidenceSceneStyle(48, 1, true, "000000000000000000001f801ffc3ffc3ffc3ffc0ff800780000000000000000") },
            { "LN-16-B-E1", new EvidenceSceneStyle(61, 5, false, "000000000000000007001fe01ff01ff01ff83ff83ff80ff007e0000000000000") },
            { "LN-16-B-E2", new EvidenceSceneStyle(64, 1, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80000000000000000") },
            { "LN-16-B-E3", new EvidenceSceneStyle(60, -2, true, "0000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ff807e0000000000000") },
            { "LN-17-B-E1", new EvidenceSceneStyle(59, -2, false, "0000000000001e001ff81ffc1ffc1ffc3ffc3ffc3ff83ff801f8000000000000") },
            { "LN-17-B-E2", new EvidenceSceneStyle(64, 2, true, "0000000000000ff01ff01ff01ff81ff81ff81ff80ff80ff80ff80f0000000000") },
            { "LN-17-B-E3", new EvidenceSceneStyle(61, 5, true, "0000000000001fe01ffc3ffc3ffc3ffc3ffc3ffc3ffc0ffc07e0000000000000") },
            { "LN-18-B-E1", new EvidenceSceneStyle(72, 3, false, "0000000000000ff03ff83fe837f81ff803c001800ff00ff00ff0000000000000") },
            { "LN-18-B-E2", new EvidenceSceneStyle(71, 5, false, "00000000000000000fe00ffc1ffc1ff81ff81ff81ff81ff00ff0000000000000") },
            { "LN-18-B-E3", new EvidenceSceneStyle(60, 5, true, "0000000000000ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8000000000000") },
            { "LN-19-B-E1", new EvidenceSceneStyle(63, 2, false, "00000000000000000c001fc03ffc3ffc3ffc7ffc1ffc03e000e0000000000000") },
            { "LN-19-B-E2", new EvidenceSceneStyle(61, -2, true, "00000000000000381ffc7ffc7ffc7ffc7ffc3ffc3ffe3ffe3fc0000000000000") },
            { "LN-19-B-E3", new EvidenceSceneStyle(60, -4, true, "0000000000000ff01ff01ff01ff81ff81ff81ff80ff80ff80ff80e0000000000") },
            { "LN-20-B-E1", new EvidenceSceneStyle(69, -2, false, "00000000000000000f000ffc1ffc1ffc3ff81ff81ff81ff80ff0000000000000") },
            { "LN-20-B-E2", new EvidenceSceneStyle(60, 2, false, "000000000000000000002000707c70fc39ec1fcc0f8c00040000000000000000") },
            { "LN-20-B-E3", new EvidenceSceneStyle(48, -1, true, "000000000000000038003f803ff83ffe7ffe7ffc07fc007c0000000000000000") },
            { "LN-21-B-E1", new EvidenceSceneStyle(65, -5, true, "000000000000001803f83ff87ffc3ffc3ffc3ffc3ffc3fe01e00000000000000") },
            { "LN-21-B-E2", new EvidenceSceneStyle(62, 1, true, "00000000000001f03ff83ff83ff83ff83ff83ffc3ffc3ff81f00000000000000") },
            { "LN-21-B-E3", new EvidenceSceneStyle(62, 1, true, "0000000000003ff83ff83ff83ff83ffc3ffc3ffc3ffc1fc007e0000000000000") },
            { "LN-22-B-E1", new EvidenceSceneStyle(60, -4, false, "0000000000001c001e001f001f800ff003f803e801f000f80070000000000000") },
            { "LN-22-B-E2", new EvidenceSceneStyle(65, 3, true, "0000000000003fc03ffc3ffc3ffc3ffc3ffc7ffc7ffc7ffc07f8000000000000") },
            { "LN-22-B-E3", new EvidenceSceneStyle(65, 3, true, "00000000000007f00ff01ff01ff01ff01ff00ff00ff80ff80ff80f0000000000") },
            { "LN-23-B-E1", new EvidenceSceneStyle(65, 1, true, "0000000000000ff01ff01ff01ff81ff81ff81ff81ff81ff80ff80f0000000000") },
            { "LN-23-B-E2", new EvidenceSceneStyle(69, 1, true, "0000000000001c783ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03c0018000000000") },
            { "LN-23-B-E3", new EvidenceSceneStyle(62, 2, true, "0000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc07fc07e0000000000000") },
            { "LN-24-B-E1", new EvidenceSceneStyle(61, -1, true, "00000000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-24-B-E2", new EvidenceSceneStyle(61, 1, true, "0000000000001fc01ff81ff81ff81ff81ff81ff81ff81ff80078000000000000") },
            { "LN-24-B-E3", new EvidenceSceneStyle(70, -5, true, "000000001ffc1ffc1ffc1ffc1ffc1ffc1ffc1ffc1ff81ff81ff81ff800380000") },
            { "LN-25-B-E1", new EvidenceSceneStyle(51, 0, false, "00000000007000f800f803f81ff81ff81e301c00000000000000000000000000") },
            { "LN-25-B-E2", new EvidenceSceneStyle(59, -3, false, "00000000000003c007e007f00ff80ff81ff81ff81ff83ff81ff8000000000000") },
            { "LN-25-B-E3", new EvidenceSceneStyle(73, -2, true, "00001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-26-B-E1", new EvidenceSceneStyle(63, 5, true, "0000000007c00ffc0ffc1ffc1ff81ff81ff81ff81ff83ff03ff000f000000000") },
            { "LN-26-B-E2", new EvidenceSceneStyle(50, 5, true, "000000000000000030003f803ffc7ffe7ffe7ffc07fc007c0000000000000000") },
            { "LN-26-B-E3", new EvidenceSceneStyle(60, 5, true, "000000000000007c3ffc3ffc3ffc3ffc3ffe3ffe3ffe3ff81000000000000000") },
            { "LN-27-B-E1", new EvidenceSceneStyle(63, 2, false, "000000000000000003f007f80ffc0ffc0ffc0ffc1ff83ff81ff8000000000000") },
            { "LN-27-B-E2", new EvidenceSceneStyle(62, -3, false, "000000000000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-27-B-E3", new EvidenceSceneStyle(70, -4, true, "0000000000003e7c3ffe3ffe3ffe3ffe3ffe3ffe3ffe3ffe03c0018000000000") },
            { "LN-28-B-E1", new EvidenceSceneStyle(64, -5, true, "0000000000000ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-28-B-E2", new EvidenceSceneStyle(70, 3, true, "0000000000003e7c3ffe3ffe3ffe3ffe7ffe7ffe7ffe7ffe03c6018000000000") },
            { "LN-28-B-E3", new EvidenceSceneStyle(47, 4, true, "000000000000000010003fe03ffc3ffc3ffc3ffc07f800580000000000000000") },
            { "LN-29-B-E1", new EvidenceSceneStyle(50, -1, false, "0000000003c007fe07fe0ffc0ffc0ffc0ffc0ffc1ffc1ff81ff803f800000000") },
            { "LN-29-B-E2", new EvidenceSceneStyle(59, 5, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80078000000000000") },
            { "LN-29-B-E3", new EvidenceSceneStyle(72, -1, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-30-B-E1", new EvidenceSceneStyle(69, -5, false, "00000000000000000f801ffc1ffc3ffc3ffc3ff81ff81ff80ff0000000000000") },
            { "LN-30-B-E2", new EvidenceSceneStyle(63, 0, true, "00000000001807fc7ffc7ffc7ffc7ffc3ffc3ffe3ffe3ffe3fc0100000000000") },
            { "LN-30-B-E3", new EvidenceSceneStyle(70, -1, true, "00000ff01ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800700000") },
            { "LN-31-B-E1", new EvidenceSceneStyle(63, -1, true, "00f801f0017007fc07fc0ffc0ffc0ffc1ffc1ffc0ffc0ff80ff8003800000000") },
            { "LN-31-B-E2", new EvidenceSceneStyle(49, 2, true, "00000000000000001e003f801fc007e01ff81ffc1ffc18380000000000000000") },
            { "LN-31-B-E3", new EvidenceSceneStyle(65, -5, true, "000000000000003007f03ff83ff81ff83ff83ff81ff81ff81f00000000000000") },
            { "LN-32-B-E1", new EvidenceSceneStyle(49, 3, false, "000000000000000000000f801fe01ff01ff81ffc0ffc01f80000000000000000") },
            { "LN-32-B-E2", new EvidenceSceneStyle(73, -2, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-32-B-E3", new EvidenceSceneStyle(64, -1, true, "000000000000000803fc7ffc7ffc7ffc7ffe7ffe3ffe3ff03c00000000000000") },
            { "LN-33-B-E1", new EvidenceSceneStyle(75, 2, false, "0000000000000fe00ff01ff01ff01ff01ff00ff007e00ff00ff00fe000000000") },
            { "LN-33-B-E2", new EvidenceSceneStyle(64, -3, true, "00000000000003f83ff83ff83ff83ffc3ffc3ffc3ffc1ffc1c00000000000000") },
            { "LN-33-B-E3", new EvidenceSceneStyle(64, 4, true, "00000000020007f80ff80ff80ff80ff81ff81ff01ff01ff01ff000f000000000") },
            { "LN-34-B-E1", new EvidenceSceneStyle(48, -4, true, "000000000000000000000ffe7ffe7ffc3ffe3ffe3ffc20000000000000000000") },
            { "LN-34-B-E2", new EvidenceSceneStyle(74, 4, true, "00000000000000f03ff83ff83ff81ff81ff81ff81ffc1ffc1f80000000000000") },
            { "LN-34-B-E3", new EvidenceSceneStyle(61, 4, true, "00000000000000003ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc0000000000000000") },
            { "LN-35-B-E1", new EvidenceSceneStyle(48, -2, false, "000000000000010003c007e00ff01ff83ff83ff80ff007e001c0000000000000") },
            { "LN-35-B-E2", new EvidenceSceneStyle(61, 3, true, "0000000000000e001ff01ffc1ffc1ffc1ffc3ff83ff81ff800f8000000000000") },
            { "LN-35-B-E3", new EvidenceSceneStyle(71, -3, true, "000000000ff00ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-36-B-E1", new EvidenceSceneStyle(60, -3, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80000000000000000") },
            { "LN-36-B-E2", new EvidenceSceneStyle(59, 0, false, "000000000000070007c007e017f03ff03ff83ff83ffc3ff007c0038000000000") },
            { "LN-36-B-E3", new EvidenceSceneStyle(62, -4, true, "00000000000003f03ff03ff83ff81ff83ff83ff81ff81ff81f00000000000000") },
            { "LN-37-B-E1", new EvidenceSceneStyle(73, -3, false, "000000000000000004000ffc0ffc1ff81ff81ff81ff81ff80ff0000000000000") },
            { "LN-37-B-E2", new EvidenceSceneStyle(65, 4, false, "0000000000000000000000006038707e79fe3fec1f8e000e0000000000000000") },
            { "LN-37-B-E3", new EvidenceSceneStyle(65, -4, true, "0000000000001fc01ffc1ffc1ffc1ffc3ffc3ffc3ff83ff80038000000000000") },
            { "LN-38-B-E1", new EvidenceSceneStyle(73, 4, true, "000001001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800780000") },
            { "LN-38-B-E2", new EvidenceSceneStyle(64, 2, true, "0000000000700ff01ff01ff01ff01ff81ff81ff80ff80ff80ff80f0000000000") },
            { "LN-38-B-E3", new EvidenceSceneStyle(60, 2, true, "000000000000000001fc3ffc3ffc3ffc3ffc3ffc3ffc3ffc1000000000000000") },
            { "LN-39-B-E1", new EvidenceSceneStyle(59, -1, true, "00000000000001f83ff83ff83ff83ffc3ffc3ffc3ffc3ffc1fc0000000000000") },
            { "LN-39-B-E2", new EvidenceSceneStyle(61, -4, true, "0000000000000ff01ff01ff81ff81ff81ff81ff80ff80ff80ff80e0000000000") },
            { "LN-39-B-E3", new EvidenceSceneStyle(63, -4, true, "000000000000000000fc3ffc3ffc3ffc3ffc3ffc3ffc3ffc3800000000000000") },
            { "LN-40-B-E1", new EvidenceSceneStyle(70, -1, false, "0000000000000fe01ff81fe817f81ff803c001800ff00ff00ff0000000000000") },
            { "LN-40-B-E2", new EvidenceSceneStyle(62, -1, true, "0000000000f00ff01ff01ff01ff81ff81ff81ff81ff81ff80ff80f0000000000") },
            { "LN-40-B-E3", new EvidenceSceneStyle(75, -1, true, "000000000ff80ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-41-B-E1", new EvidenceSceneStyle(53, 4, true, "00000000000000001ff81ffc1ffc1ffc3ffc3ffc3ff81ff80000000000000000") },
            { "LN-41-B-E2", new EvidenceSceneStyle(65, 4, true, "0000000000001f001ff81ffc1ffc1ffc3ffc3ffc3ff83ff800f8000000000000") },
            { "LN-41-B-E3", new EvidenceSceneStyle(72, -5, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-42-B-E1", new EvidenceSceneStyle(52, 4, true, "000000000000000007f83ff83ffe3ffe3ffe1ff81ff01e000000000000000000") },
            { "LN-42-B-E2", new EvidenceSceneStyle(51, -2, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80000000000000000") },
            { "LN-42-B-E3", new EvidenceSceneStyle(61, -4, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80000000000000000") },
            { "LN-43-B-E1", new EvidenceSceneStyle(64, 3, true, "00000000000000001ff81ff81ff81ff81ff81ff81ff81ff80000000000000000") },
            { "LN-43-B-E2", new EvidenceSceneStyle(71, 4, false, "000000000000000004000ff81ffc1ffc1ffc1ff81ff81ff81ff0006000000000") },
            { "LN-43-B-E3", new EvidenceSceneStyle(69, 3, true, "00000fc01ffc1ffc1ffc1ffc1ff81ff81ff81ff81ff81ff81ff81ff800380000") },
            { "LN-44-B-E1", new EvidenceSceneStyle(61, 1, true, "0000000000003ff03ffc3ffc3ffc3ffc7ffc7ffc7ffc7ffc07fc000000000000") },
            { "LN-44-B-E2", new EvidenceSceneStyle(53, -1, true, "00000000000000200ff81ff81ffe1ffe1ffe1ff81ff01e000000000000000000") },
            { "LN-44-B-E3", new EvidenceSceneStyle(51, 3, true, "00000000000000001c003ff83ffc3ffc3ffc3ffc07fc00780000000000000000") },
            { "LN-45-B-E1", new EvidenceSceneStyle(53, -5, true, "00000000000000003e003ff01ffc3ffc3ffc3ffc07fc00380000000000000000") },
            { "LN-45-B-E2", new EvidenceSceneStyle(52, -5, true, "00000000000018001ff81ff81ff81ff81ff81ff81ff81ff80000000000000000") },
            { "LN-45-B-E3", new EvidenceSceneStyle(61, -1, true, "00000000000000003ff03ffe3ffe3ffe3ffe7ffc7ffc3ffc001c000000000000") },
            { "LN-46-B-E1", new EvidenceSceneStyle(61, -4, true, "000000000000000001fc3ffc7ffc7ffc7ffc3ffe3ffe3ff03e00000000000000") },
            { "LN-46-B-E2", new EvidenceSceneStyle(63, -5, true, "0000000007f01ff03ff03ff01ff81ff81ff81ff81ff81ff80ff80f0000000000") },
            { "LN-46-B-E3", new EvidenceSceneStyle(70, 2, true, "00001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81f000000") },
            { "LN-47-B-E1", new EvidenceSceneStyle(61, 2, true, "0000000000000ff81ff81ff81ff81ff81ff81ff81ff81ff81ff8000000000000") },
            { "LN-47-B-E2", new EvidenceSceneStyle(50, -1, true, "0000000000001f001ff81ff83ffc3ffc3ffe3ffe0ffe00700000000000000000") },
            { "LN-47-B-E3", new EvidenceSceneStyle(74, -5, true, "00000000000018001ffc1ffc1ffc3ffc3ffc3ffc3ffc3ffc07bc000000000000") },
            { "LN-48-B-E1", new EvidenceSceneStyle(48, -2, false, "0000000003c007fc07fc0ffc0ffc0ffc0ffc0ff81ff81ff80ff803f800000000") },
            { "LN-48-B-E2", new EvidenceSceneStyle(60, -3, true, "0000000000000ff80ff80ff81ff81ff81ff81ff81ff81ff01ff000f000000000") },
            { "LN-48-B-E3", new EvidenceSceneStyle(51, -3, true, "00000000000000003f803ffc3ffc7ffc7ffc7ffc03fc00000000000000000000") },
            { "LN-49-B-E1", new EvidenceSceneStyle(61, 5, false, "000000000000000007e00ff01ff81ff81ff81ff81ff80ff807f0000000000000") },
            { "LN-49-B-E2", new EvidenceSceneStyle(64, -1, true, "00000000000001f83ff87ff87ffc3ffc3ffc3ffc3ffc3ffc3fc0100000000000") },
            { "LN-49-B-E3", new EvidenceSceneStyle(72, 3, true, "000000001ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff81ff800000000") },
            { "LN-50-B-E1", new EvidenceSceneStyle(61, 4, true, "00000000000000f83ff83ff83ff83ff83ff81ffc1ffc1ff81f00000000000000") },
            { "LN-50-B-E2", new EvidenceSceneStyle(74, -5, true, "0000000000001c001ff81ffc1ffc3ffc3ffc3ffc3ffc1ffc07b8000000000000") },
            { "LN-50-B-E3", new EvidenceSceneStyle(73, 5, true, "0000000000003e7c3ffc3ffc3ffc3ffc3ffc3ffc3ffc3ffc03c4018000000000") },
        };

        public static EvidenceSceneStyle For(string id) => Styles.TryGetValue(id, out var style)
            ? style : throw new InvalidOperationException("Delil sunum kaydı eksik: " + id);

        // Surface roles follow the existing approved anchors (left to right in the manifest),
        // rather than moving objects onto guessed coordinates. s=shelf/ledge; t=table/counter;
        // f=floor/low platform. Different rooms retain their own incident-light balance.
        static readonly Dictionary<string, string> Surfaces = new Dictionary<string, string>
        {
            { "Study", "ttsstftf" }, { "Notary", "tsststtf" },
            { "Theatre", "tttftfft" }, { "Cinema", "ttsstttt" },
            { "room-05", "stf" }, { "room-06", "stf" }, { "room-07", "tff" },
            { "room-08", "ttf" }, { "room-09", "stf" }, { "room-10", "tts" },
            { "room-11", "ttf" }, { "room-12", "tsf" }, { "room-13", "tst" },
            { "room-14", "tts" }, { "room-15", "stf" }, { "room-16", "ttt" },
            { "room-17", "tff" }, { "room-18", "tsf" }, { "room-19", "stf" },
            { "room-20", "ttf" }, { "room-21", "tsf" }, { "room-22", "tsf" },
            { "room-23", "ssf" }, { "room-24", "ttf" }, { "room-25", "tsf" },
            { "room-26", "stf" }, { "room-27", "tsf" }, { "room-28", "ttf" },
            { "room-29", "stf" }, { "room-30", "ttf" }, { "room-31", "ttf" },
            { "room-32", "ttf" }, { "room-33", "ttf" }, { "room-34", "ttf" }
        };

        public static float SurfaceScale(string room, int index, float y, float height)
        {
            // Flat art gets a mild perspective compression on horizontal supports.
            char surface = Surfaces.TryGetValue(room, out var roles) ? roles[index % roles.Length] : 't';
            // Low anchors are always horizontal floor supports, including legacy layouts
            // that select their anchor order independently from the evidence index.
            if (y > height * .78f) surface = 'f';
            return surface == 'f' ? .48f : surface == 's' ? .72f : Mathf.Lerp(.65f, .76f, Mathf.Clamp01(y / height));
        }

        public static Color IncidentLight(string room, bool flat)
        {
            // Neutral paper is warmed in timber interiors and cooled under outdoor/utility light.
            // Opacity stays >= .94: clues remain discoverable without UV.
            switch (room)
            {
                case "room-06": case "room-08": case "room-19": case "room-24":
                case "room-26": case "room-28": case "room-29": case "room-30":
                case "room-31": case "room-32":
                    return new Color(.86f, .94f, .97f, flat ? .94f : .97f);
                case "room-14": case "room-21":
                    return new Color(.94f, .84f, .88f, flat ? .95f : .98f);
                case "Theatre": case "Cinema": case "room-15": case "room-25": case "room-34":
                    return new Color(.94f, .86f, .75f, flat ? .95f : .98f);
                default:
                    return new Color(.97f, .92f, .83f, flat ? .94f : .97f);
            }
        }
    }

    // Parent hit rect only makes the graphic eligible for picking. The actual tap follows
    // the transformed sprite silhouette plus 6 room units of touch tolerance, not its clear tile.
    // This also works with non-readable atlases and never blocks unrelated prop corners.
    public sealed class EvidenceSilhouetteRaycast : MonoBehaviour, ICanvasRaycastFilter
    {
        public RectTransform picture;
        public EvidenceSceneStyle style;
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!picture || style == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(picture, screenPoint, eventCamera, out var local))
                return false;
            var rect = picture.rect;
            float tolerance = 6f;
            float cellWidth = rect.width / 16f, cellHeight = rect.height / 16f;
            float x = local.x - rect.xMin, y = rect.yMax - local.y;
            int nearX = Mathf.FloorToInt(x / cellWidth), nearY = Mathf.FloorToInt(y / cellHeight);
            int reachX = Mathf.CeilToInt(tolerance / cellWidth), reachY = Mathf.CeilToInt(tolerance / cellHeight);
            for (int row = Mathf.Max(0, nearY - reachY); row <= Mathf.Min(15, nearY + reachY); row++)
                for (int column = Mathf.Max(0, nearX - reachX); column <= Mathf.Min(15, nearX + reachX); column++)
                {
                    if ((style.silhouette[row] & (1 << column)) == 0) continue;
                    float dx = Mathf.Max(column * cellWidth - x, 0, x - (column + 1) * cellWidth);
                    float dy = Mathf.Max(row * cellHeight - y, 0, y - (row + 1) * cellHeight);
                    if (dx * dx + dy * dy <= tolerance * tolerance) return true;
                }
            return false;
        }
    }
}
