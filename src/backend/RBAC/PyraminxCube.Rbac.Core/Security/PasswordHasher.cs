using System.Security.Cryptography;
using System.Text;

namespace PyraminxCube.Rbac.Core.Security
{
    /// <summary>
    /// 密码哈希工具
    /// 使用 PBKDF2-SHA256 算法（100000 次迭代、16 字节盐 + 32 字节哈希，Base64 共 48 字节）
    /// </summary>
    public static class PasswordHasher
    {
        /// <summary>
        /// 加密密码
        /// </summary>
        /// <param name="password">明文密码</param>
        /// <returns>Base64 编码的盐+哈希（48 字节）</returns>
        public static string Hash(string password)
        {
            // 生成随机盐
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            // 使用 PBKDF2 生成哈希
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000,
                HashAlgorithmName.SHA256,
                32);

            // 合并盐和哈希
            byte[] hashBytes = new byte[48];
            Array.Copy(salt, 0, hashBytes, 0, 16);
            Array.Copy(hash, 0, hashBytes, 16, 32);

            return Convert.ToBase64String(hashBytes);
        }

        /// <summary>
        /// 验证密码
        /// </summary>
        /// <param name="password">明文密码</param>
        /// <param name="storedHash">存储的哈希（Base64）</param>
        /// <returns>密码是否匹配</returns>
        public static bool Verify(string password, string storedHash)
        {
            byte[] hashBytes = Convert.FromBase64String(storedHash);

            byte[] salt = new byte[16];
            Array.Copy(hashBytes, 0, salt, 0, 16);

            var hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000,
                HashAlgorithmName.SHA256,
                32);

            for (int i = 0; i < 32; i++)
            {
                if (hashBytes[i + 16] != hash[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
