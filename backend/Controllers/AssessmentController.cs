using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.DTOs;
using backend.Extensions;
using backend.Models;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "student")]
    public class AssessmentController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AssessmentController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("internship/{internshipId}/questions")]
        public IActionResult GetAssessmentQuestions(int internshipId)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var hasApplied = _context.Applications.Any(x =>
                x.UserId == userId &&
                x.InternshipId == internshipId);

            if (!hasApplied)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "You can only take assessments for internships you applied to"
                });
            }

            var internship = _context.Internships
                .Include(x => x.Questions)
                .FirstOrDefault(x => x.Id == internshipId);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            if (!internship.IsAssessmentEnabled)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Assessment is not enabled for this internship"
                });
            }

            var takeCount = Math.Min(
                internship.AssessmentQuestionCount,
                internship.Questions.Count);

            var questions = internship.Questions
                .OrderBy(_ => Guid.NewGuid())
                .Take(takeCount)
                .Select(x => new AssessmentQuestionResponseDto
                {
                    Id = x.Id,
                    QuestionText = x.QuestionText,
                    OptionA = x.OptionA,
                    OptionB = x.OptionB,
                    OptionC = x.OptionC,
                    OptionD = x.OptionD
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Assessment questions fetched successfully",
                data = questions
            });
        }

        [HttpPost("submit")]
        public IActionResult SubmitAssessment(SubmitAssessmentDto dto)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var hasApplied = _context.Applications.Any(x =>
                x.UserId == userId &&
                x.InternshipId == dto.InternshipId);

            if (!hasApplied)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "You can only submit assessments for internships you applied to"
                });
            }

            var alreadySubmitted = _context.InternshipAssessmentResults.Any(x =>
                x.UserId == userId &&
                x.InternshipId == dto.InternshipId);

            if (alreadySubmitted)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Assessment already submitted"
                });
            }

            var internship = _context.Internships.Find(dto.InternshipId);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            if (!internship.IsAssessmentEnabled)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Assessment is not enabled for this internship"
                });
            }

            var questionIds = dto.Answers.Select(x => x.QuestionId).ToList();

            var questions = _context.InternshipQuestions
                .Where(x =>
                    x.InternshipId == dto.InternshipId &&
                    questionIds.Contains(x.Id))
                .ToList();

            var score = dto.Answers.Count(answer =>
                questions.Any(question =>
                    question.Id == answer.QuestionId &&
                    string.Equals(
                        question.CorrectOption,
                        answer.SelectedOption,
                        StringComparison.OrdinalIgnoreCase)));

            var higherScores = _context.InternshipAssessmentResults.Count(x =>
                x.InternshipId == dto.InternshipId &&
                x.Score > score);

            var result = new InternshipAssessmentResult
            {
                InternshipId = dto.InternshipId,
                UserId = userId,
                Score = score,
                TotalQuestions = dto.Answers.Count,
                Rank = higherScores + 1,
                SubmittedAt = DateTime.Now
            };

            _context.InternshipAssessmentResults.Add(result);
            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Assessment submitted successfully",
                data = new
                {
                    result.Id,
                    result.InternshipId,
                    result.UserId,
                    result.Score,
                    result.TotalQuestions,
                    result.Rank,
                    Grade = GetGrade(result.Score, result.TotalQuestions),
                    result.SubmittedAt
                }
            });
        }

        private static string GetGrade(int score, int totalQuestions)
        {
            if (totalQuestions <= 0)
            {
                return "Failed";
            }

            var percent = score * 100m / totalQuestions;

            if (percent >= 90) return "Outstanding";
            if (percent >= 75) return "Excellent";
            if (percent >= 60) return "Passed";
            return "Failed";
        }
    }
}
