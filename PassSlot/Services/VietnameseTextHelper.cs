using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace PassSlot.Services
{
    /// <summary>
    /// Tiện ích chuẩn hóa và tìm kiếm tiếng Việt không phân biệt dấu, chữ hoa/thường và đ/Đ.
    /// </summary>
    public static class VietnameseTextHelper
    {
        public static string RemoveDiacritics(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string trimmed = input.Trim();
            string decomposed = trimmed.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);

            foreach (char ch in decomposed)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (category == UnicodeCategory.NonSpacingMark)
                    continue;

                if (ch == 'đ' || ch == 'Đ')
                {
                    sb.Append('d');
                }
                else
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>
        /// Trả về từ khóa tên môn thể thao theo mã danh mục để hỗ trợ tìm kiếm theo môn.
        /// </summary>
        public static string GetSportKeywords(int categoryId)
        {
            return categoryId switch
            {
                1 => "cau long badminton",
                2 => "pickleball pickle ball",
                3 => "bong da da bong san co football soccer",
                4 => "gym fitness the hinh",
                5 => "spa massage thu gian",
                _ => string.Empty
            };
        }

        /// <summary>
        /// Kiểm tra các trường văn bản có khớp với từ khóa tìm kiếm (không dấu, không phân biệt hoa/thường, xử lý đ/Đ).
        /// Hỗ trợ khớp nguyên cụm hoặc khớp đủ toàn bộ từ khóa (VD: "san tien bo" khớp "Sân Cầu Lông Tiến Bộ").
        /// </summary>
        public static bool MatchesSearch(string? query, params string?[] fields)
        {
            string normalizedQuery = RemoveDiacritics(query);
            if (string.IsNullOrEmpty(normalizedQuery))
                return true;

            string combined = string.Join(" ",
                fields.Where(f => !string.IsNullOrWhiteSpace(f)).Select(RemoveDiacritics));

            if (string.IsNullOrEmpty(combined))
                return false;

            if (combined.Contains(normalizedQuery, StringComparison.Ordinal))
                return true;

            var tokens = normalizedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return tokens.Length > 0 && tokens.All(token => combined.Contains(token, StringComparison.Ordinal));
        }
    }
}
