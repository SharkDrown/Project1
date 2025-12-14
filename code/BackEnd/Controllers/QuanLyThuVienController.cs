using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BackEnd.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
namespace BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuanLyThuVienController : ControllerBase
    {
        private readonly QuanLyThuVienContext _context;

        public QuanLyThuVienController(QuanLyThuVienContext context)
        {
            _context = context;
        }
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            var sach = _context.Saches.FirstOrDefault(s => s.MaSach == id);
            if (sach == null)
            {
                return NotFound(new { message = $"Không tìm thấy sách có mã {id}" });
            }
            return Ok(sach);
        }
        [HttpGet("theloai/count")] 
        public async Task<ActionResult<IEnumerable<TheLoaiWithCount>>> GetTheLoaiWithCounts()
        {
            var result = await _context.TheLoais
                .Select(t => new TheLoaiWithCount
                {
                    MaTl = t.MaTl,
                    TenTl = t.TenTl,
                    Count = _context.Saches.Count(s => s.MaTl == t.MaTl) 
                })
                .OrderBy(t => t.TenTl)
                .ToListAsync();

            return Ok(result);
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<SachDto>>> GetSaches(
            string? query = null,
            string? sortBy = "asc",
            int page = 1,
            int size = 9,
            [FromQuery] List<string>? theLoaiIds = null)
            {
              try
              {
                
                var saches = _context.Saches
                 .Include(s => s.TacGia) 
                 .AsQueryable();

                
                if (!string.IsNullOrEmpty(query))
                {
                    string keyword = query.Trim().ToLower();
                    saches = saches.Where(s =>
                        EF.Functions.Like(s.TuaSach.ToLower(), $"%{keyword}%") ||
                        s.TacGia.Any(t => EF.Functions.Like(t.TenTg.ToLower(), $"%{keyword}%")));
                }

               
                if (theLoaiIds != null && theLoaiIds.Any())
                {
                    saches = saches.Where(s => theLoaiIds.Contains(s.MaTl));
                }

                
                var totalCount = await saches.CountAsync();
                // Sắp xếp
                if (!string.IsNullOrEmpty(sortBy) && sortBy.ToLower() == "desc")
                {
                    saches = saches.OrderByDescending(s => s.TuaSach);
                }
                
                else if (sortBy == "rating")
                {
                    saches = saches
                        .OrderByDescending(s => s.DanhGiaSaches.Average(d => d.SoSao))
                        .ThenBy(s => s.TuaSach);
                }
                else
                {
                    saches = saches.OrderBy(s => s.TuaSach);
                }
                var result = await saches
                    .Include(s => s.TacGia) 
                    //.OrderBy(s => s.TuaSach)
                    .Skip((page - 1) * size)
                    .Take(size)
                    .Select(s => new SachDto
                    {
                        MaSach = s.MaSach,
                        TuaSach = s.TuaSach,
                        TenTg = s.TacGia.Any()
                            ? string.Join(", ", s.TacGia.Select(t => t.TenTg))
                            : "Không có tác giả",
                        SoLuong = s.SoLuong
                    })
                    .ToListAsync();


               
                return Ok(new PagedResult<SachDto>
                {
                    Data = result,
                    TotalCount = totalCount,
                    Page = page,
                    Size = size,
                    TotalPages = (int)Math.Ceiling((double)totalCount / size)
                });
            }
            catch (Exception ex)
              {
                return StatusCode(500, new
                {
                    message = "Lỗi khi tìm kiếm sách",
                    error = ex.Message
                });
              }
            }
        // 📘 Lấy danh sách đánh giá của 1 cuốn sách
        [HttpGet("danhgia/{maSach}")]
        public async Task<IActionResult> GetDanhGiaTheoSach(int maSach)
        {
            var danhGias = await _context.DanhGiaSaches
                .Include(d => d.MaDgNavigation)
                .Where(d => d.MaSach == maSach)
                .OrderByDescending(d => d.NgayDg)
                .Select(d => new
                {
                    d.MaDg,
                    HoTen = d.MaDgNavigation.HoTen,
                    d.SoSao,
                    d.BinhLuan,
                    NgayDg = d.NgayDg,
                })
                .ToListAsync();

            return Ok(danhGias);
        }

        // 📝 Thêm mới 1 đánh giá sách
        [Authorize]
        [HttpPost("danhgia")]
        public async Task<IActionResult> PostDanhGia([FromBody] DanhGiaSach danhGia)
        {
            // 💡 KHUYẾN NGHỊ: Thêm kiểm tra validation của model state
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // 1. Lấy ID Tài khoản (MaTK) từ token
                // ClaimTypes.NameIdentifier HOẶC "sub" đều đang chứa MaTK theo JwtService của bạn
                var maTkClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                     ?? User.FindFirst("sub")?.Value;

                if (!int.TryParse(maTkClaim, out int maTk))
                {
                    return Unauthorized(new { message = "Không thể xác định tài khoản từ token." });
                }

                // 2. 🚨 BƯỚC KHẮC PHỤC LỖI 547: Tìm MaDG từ MaTK
                var docGia = await _context.DocGia
                    .FirstOrDefaultAsync(dg => dg.MaTk == maTk);

                if (docGia == null)
                {
                    // Tài khoản có tồn tại nhưng không có bản ghi DocGia, gây lỗi FK
                    return Forbid();
                }

                // 3. Gán MaDG chính xác (ID có trong bảng DocGia)
                danhGia.MaDg = docGia.MaDg;

                // Kiểm tra cơ bản
                if (danhGia == null || danhGia.MaSach <= 0)
                {
                    return BadRequest(new { message = "Dữ liệu đánh giá không hợp lệ." });
                }

                // 4. Kiểm tra đã từng đánh giá chưa (Sử dụng MaDg đã tìm được)
                var existing = await _context.DanhGiaSaches
                    .FirstOrDefaultAsync(d => d.MaSach == danhGia.MaSach && d.MaDg == danhGia.MaDg);

                if (existing != null)
                {
                    // Cập nhật nếu đã có
                    existing.SoSao = danhGia.SoSao;
                    existing.BinhLuan = danhGia.BinhLuan;
                    existing.NgayDg = DateOnly.FromDateTime(DateTime.Now);
                    _context.DanhGiaSaches.Update(existing);
                }
                else
                {
                    // Thêm mới
                    danhGia.NgayDg = DateOnly.FromDateTime(DateTime.Now);
                    _context.DanhGiaSaches.Add(danhGia);
                }

                // 5. Lưu vào DB (Lúc này MaDg đã hợp lệ)
                await _context.SaveChangesAsync();

                // 6. Trả về kết quả thành công
                return Ok(
                    new
                    {
                        message = "Đánh giá thành công!",
                        data = new
                        {
                            maSach = danhGia.MaSach,
                            hoTen = docGia.HoTen, // Dùng HoTen của docGia đã tìm được
                            soSao = danhGia.SoSao,
                            binhLuan = danhGia.BinhLuan,
                            ngayDg = danhGia.NgayDg
                        }
                    });
            }
            catch (Exception ex)
            {
                // ... (Khối catch để xử lý và log lỗi) ...
                var errorMessage = ex.Message;
                var innerEx = ex.InnerException;
                while (innerEx != null)
                {
                    errorMessage = innerEx.Message;
                    if (innerEx is Microsoft.Data.SqlClient.SqlException sqlEx)
                    {
                        errorMessage = $"SQL Error ({sqlEx.Number}): {sqlEx.Message}";
                        break;
                    }
                    innerEx = innerEx.InnerException;
                }

                Console.WriteLine($"[LỖI 500 DANHGIA] {errorMessage} - StackTrace: {ex.StackTrace}");

                return StatusCode(500, new
                {
                    message = "Lỗi server khi thêm/cập nhật đánh giá. Vui lòng kiểm tra dữ liệu.",
                    error = errorMessage
                });
            }
        }
        [Authorize]
        [HttpDelete("danhgia/{maSach}/{maDg}")]
        public async Task<IActionResult> DeleteDanhGia(int maSach, int maDg)
        {



            //var maDgClaim =
            //    User.FindFirst("sub")?.Value ??                                     
            //    User.FindFirst("nameid")?.Value ??
            //    User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value ??
            //    User.FindFirst("unique_name")?.Value;                               
            // Bổ sung
            // 1. Lấy vai trò người dùng (Bắt buộc phải có)
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value
                           ?? User.FindFirst("role")?.Value; // Fallback nếu ClaimTypes.Role bị thiếu

            // 2. Kiểm tra vai trò Admin/Nhân viên ngay lập tức
            if (userRole == "Admin" || userRole == "NhanVien")
            {
                // 💡 Nếu là Admin/Nhân viên, họ có quyền xóa bất kể MaDg nào
                // Chúng ta có thể bỏ qua việc tìm kiếm currentUserMaDg cho mục đích này.

                var danhGiaToDelete = await _context.DanhGiaSaches
                    .FirstOrDefaultAsync(d => d.MaSach == maSach && d.MaDg == maDg);

                if (danhGiaToDelete == null)
                    return NotFound(new { message = "Không tìm thấy bình luận." });

                _context.DanhGiaSaches.Remove(danhGiaToDelete);
                await _context.SaveChangesAsync();

                return Ok(new { message = $"Admin/NV đã xóa bình luận của độc giả {maDg} thành công!" });
            }
            // Lấy mã độc giả từ claim
            var maDgClaim = User.FindFirst("MaDocGia")?.Value;
            // Nếu không tìm thấy MaDocGia, fallback về các claim MaTK cũ (để xử lý Admin/NV hoặc token cũ)
            if (string.IsNullOrEmpty(maDgClaim))
            {
                maDgClaim = User.FindFirst("sub")?.Value
                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            }
            // Hết bổ sung
            if (!int.TryParse(maDgClaim, out int currentUserMaDg))
            {
                return Unauthorized(new { message = "Không thể xác định người dùng từ token." });
            }
            


            // Tìm bình luận theo mã sách và mã người dùng
            var danhGia = await _context.DanhGiaSaches
                .FirstOrDefaultAsync(d => d.MaSach == maSach && d.MaDg == maDg);

            if (danhGia == null)
                return NotFound(new { message = "Không tìm thấy bình luận." });

            if (danhGia.MaDg != currentUserMaDg)
            {
                return Forbid("Bạn không có quyền xóa bình luận này.");
            }

            //bool isAuthorized = false;

            // 1. Kiểm tra vai trò Admin/Nhân viên
            //if (userRole == "Admin" || userRole == "NhanVien")
            //{
            //    isAuthorized = true;
            //}
            // 2. Kiểm tra có phải chủ sở hữu không (DocGia)
            //else if (danhGia.MaDg == currentUserMaDg)
            //{
            //    isAuthorized = true;
            //}

            //if (!isAuthorized)
            //{
            //    return Forbid("Bạn không có quyền xóa bình luận này.");
            //}

            _context.DanhGiaSaches.Remove(danhGia);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Đã xóa bình luận thành công!" });
        }

    }
}
