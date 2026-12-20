using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Services
{
    public class ArticleService
    {
        private readonly ArticleDAO articles;
        public ArticleService() : this(new ArticleDAO()) { }
        public ArticleService(ArticleDAO articles) { this.articles=articles; }
        public IList<Article> List(bool publishedOnly) { return articles.List(publishedOnly); }
        public Article Get(string slug) { return articles.Get(slug); }
        public Article GetById(int id) { return articles.GetById(id); }
        public int Save(Article article,int? userId)
        {
            article.Slug=Slugify(article.Slug ?? article.Title);
            if(String.IsNullOrEmpty(article.Slug)) throw new InvalidOperationException("Slug bài viết không hợp lệ.");
            if(article.Status!="Draft" && article.Status!="Published") throw new InvalidOperationException("Trạng thái bài viết không hợp lệ.");
            article.Content=article.Content ?? String.Empty;
            return articles.Save(article,userId);
        }
        public bool Delete(int id) { return articles.Delete(id); }
        public static string Slugify(string value)
        {
            string text=(value??String.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder result=new StringBuilder(); bool dash=false;
            foreach(char ch in text)
            {
                if(CharUnicodeInfo.GetUnicodeCategory(ch)==UnicodeCategory.NonSpacingMark) continue;
                if(Char.IsLetterOrDigit(ch)) { result.Append(ch); dash=false; }
                else if(!dash && result.Length>0) { result.Append('-'); dash=true; }
            }
            return Regex.Replace(result.ToString().Trim('-'),"-+","-");
        }
    }
}
