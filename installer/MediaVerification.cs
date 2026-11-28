// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Security.Cryptography;

namespace RuntimeSetup
{
    // Optional trusted-media preflight before an approved preparation step.
    public sealed class MediaVerification
    {
        readonly long size;
        readonly string hash;
        readonly string algorithm;
        public MediaVerification(long expectedSize, string expectedDigest, string algorithmName)
        {
            if (expectedSize <= 0) throw new ArgumentOutOfRangeException("expectedSize");
            if (algorithmName != "SHA1" && algorithmName != "SHA256")
                throw new ArgumentException("Unsupported digest algorithm");
            int len = algorithmName == "SHA1" ? 40 : 64;
            if (String.IsNullOrEmpty(expectedDigest) || expectedDigest.Length != len)
                throw new ArgumentException("Invalid expected digest");
            foreach (char c in expectedDigest) if (!Uri.IsHexDigit(c))
                throw new ArgumentException("Invalid expected digest");
            size = expectedSize; hash = expectedDigest.ToUpperInvariant(); algorithm = algorithmName;
        }

        public void Verify(string path, Action<string> status)
        {
            if (status == null) status = _ => {};
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var digest = HashAlgorithm.Create(algorithm))
            {
                if (stream.Length != size) throw new InvalidDataException("Original media size mismatch.");
                byte[] buffer = new byte[1024 * 1024];
                int read, last = -1;
                long processed = 0;
                while ((read = stream.Read(buffer, 0, buffer.Length)) != 0)
                {
                    digest.TransformBlock(buffer, 0, read, null, 0);
                    processed += read;
                    int pct = (int)(processed * 100.0 / size);
                    if (pct != last && pct < 100) { status("Verifying media digest: " + pct + "%"); last = pct; }
                }
                digest.TransformFinalBlock(new byte[0], 0, 0);
                if (processed != size || stream.Length != size ||
                    BitConverter.ToString(digest.Hash).Replace("-", "") != hash)
                    throw new InvalidDataException("Original media digest mismatch.");
            }
            status("Original media verified.");
        }

        // Preserve the existing transaction API and validate before the delegated preparation.
        public PrepareFromIso Wrap(PrepareFromIso actualPreparation)
        {
            if (actualPreparation == null) throw new ArgumentNullException("actualPreparation");
            return (input, stage, status) => {
                Verify(input, status);
                actualPreparation(input, stage, status);
            };
        }
    }
}
