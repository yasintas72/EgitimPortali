using AutoMapper;
using EgitimPortali.Models;
using EgitimPortali.ViewModels;

namespace EgitimPortali.Mapping
{
    public class MapProfile : Profile
    {
        public MapProfile()
        {
            // Kayıt formu (RegisterViewModel) <-> AppUser eşlemesi
            CreateMap<RegisterViewModel, AppUser>()
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName.Trim()))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email.Trim()))
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Email.Trim()))
                .ReverseMap();

            // Ders (Lesson) -> Video Oynatıcı DTO eşlemesi
            CreateMap<Lesson, LessonPreviewDto>()
                .ForMember(dest => dest.VideoUrl, opt => opt.MapFrom(src => src.VideoUrl ?? string.Empty))
                .ForMember(dest => dest.Content, opt => opt.MapFrom(src => src.Content ?? string.Empty));

            // Kurs (Course) -> Dashboard Popüler Kurs İstatistiği eşlemesi
            CreateMap<Course, TopCourseStatViewModel>()
                .ForMember(dest => dest.CourseId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.Name : "-"));

            // Kayıt/Satış (CourseEnrollment) -> Özet DTO eşlemesi
            CreateMap<CourseEnrollment, EnrollmentSummaryDto>()
                .ForMember(dest => dest.StudentName, opt => opt.MapFrom(src =>
                    src.User != null && !string.IsNullOrWhiteSpace(src.User.FullName)
                        ? src.User.FullName
                        : (src.User != null ? src.User.UserName : string.Empty)))
                .ForMember(dest => dest.StudentEmail, opt => opt.MapFrom(src => src.User != null ? src.User.Email : string.Empty))
                .ForMember(dest => dest.CourseTitle, opt => opt.MapFrom(src => src.Course != null ? src.Course.Title : string.Empty))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src =>
                    src.Course != null && src.Course.Category != null ? src.Course.Category.Name : "-"));

            // Değerlendirme (CourseReview) -> Özet DTO eşlemesi
            CreateMap<CourseReview, ReviewSummaryDto>()
                .ForMember(dest => dest.StudentName, opt => opt.MapFrom(src =>
                    src.User != null && !string.IsNullOrWhiteSpace(src.User.FullName)
                        ? src.User.FullName
                        : (src.User != null ? src.User.UserName : string.Empty)))
                .ForMember(dest => dest.CourseTitle, opt => opt.MapFrom(src => src.Course != null ? src.Course.Title : string.Empty))
                .ForMember(dest => dest.Comment, opt => opt.MapFrom(src => src.Comment ?? string.Empty))
                .ForMember(dest => dest.ReviewDate, opt => opt.MapFrom(src => src.UpdatedDate ?? src.CreatedDate));
        }
    }
}