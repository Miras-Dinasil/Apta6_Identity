using Apta6_Identity.Data;
using Apta6_Identity.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Apta6_Identity.Controllers
{
    public class StudentsController : Controller
    {
        private readonly AppDbContext _context;

        public StudentsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Students (Іздеу және Пагинация)
        public async Task<IActionResult> Index(string searchString, int pageNumber = 1)
        {
            // 1. Сұрауды бастау
            var query = _context.Students.AsNoTracking();

            // 2. Іздеу (Аты, тегі, мамандығы бойынша)
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(s => s.FirstName.Contains(searchString)
                                      || s.LastName.Contains(searchString)
                                      || s.Specialty.Contains(searchString));
            }

            // 3. Пагинация (Әр бетте 5 жазба)
            pageNumber = Math.Max(pageNumber, 1);
            const int pageSize = 5;

            var totalCount = await query.CountAsync();
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            ViewBag.CurrentPage = pageNumber;
            ViewBag.SearchString = searchString; // Іздеуді келесі бетке беру үшін

            var students = await query
                .OrderBy(s => s.Id) // МІНДЕТТІ ТҮРДЕ СҰРЫПТАУ КЕРЕК
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return View(students);
        }

        // GET: Students/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Students/Create (Файл жүктеумен)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Student student, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                // 4. Файлды тексеру
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Өлшемін тексеру (2 МБ)
                    if (imageFile.Length > 2 * 1024 * 1024)
                    {
                        ModelState.AddModelError("ProfileImagePath", "Файл өлшемі 2 МБ-тан аспауы керек.");
                        return View(student);
                    }

                    // Кеңейтімін тексеру
                    var extension = Path.GetExtension(imageFile.FileName).ToLower();
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                    if (!allowedExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("ProfileImagePath", "Тек .jpg, .jpeg және .png файлдарын жүктеуге болады.");
                        return View(student);
                    }

                    // 5. Файлды сақтау (Guid арқылы жаңа ат беру)
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                    Directory.CreateDirectory(uploadsFolder); // Қалта жоқ болса құру

                    var newFileName = Guid.NewGuid().ToString() + extension;
                    var filePath = Path.Combine(uploadsFolder, newFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(stream);
                    }

                    // Дерекқорға салыстырмалы жолды сақтау
                    student.ProfileImagePath = "/uploads/" + newFileName;
                }

                _context.Add(student);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(student);
        }
    }
}