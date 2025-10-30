using KairosWebAPI.Helpers;
using Microsoft.AspNetCore.Mvc;
using KairosWebAPI.Models.Dto;
using KairosWebAPI.Services.KairosService;
using KairosWebAPI.Services.TokenService;
using KairosWebAPI.Services.EpicorAuthService;

namespace KairosWebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly ITokenService _tokenService;
        private readonly IKairosService _kairosService;
        private readonly IEpicorAuthService _epicorAuthService;

        public AccountController(ITokenService tokenService, IKairosService kairosService, IEpicorAuthService epicorAuthService)
        {
            this._tokenService = tokenService;
            this._kairosService = kairosService;
            this._epicorAuthService = epicorAuthService;
        }

        [HttpPost, Route("login")]
        public async Task<IActionResult> Login(LoginDto loginDto)
        {
            try
            {
                if (string.IsNullOrEmpty(loginDto.UserId) || string.IsNullOrEmpty(loginDto.Password))
                    return BadRequest("Username and/or Password not specified");

                // STEP 1: Try original Kairos validation first
                var isValidKairosUser = await _kairosService.ValidateUser(loginDto);

                if (isValidKairosUser)
                {
                    // Success with original method
                    var token = await _tokenService.GenerateToken(new AppUser()
                    {
                        UserId = loginDto.UserId,
                        Password = loginDto.Password
                    });
                    return Ok(ServiceResponse<string>.ReturnResultWith200(token));
                }

                // STEP 2: If Kairos validation failed, try Epicor authentication
                var epicorResponse = await _epicorAuthService.AuthenticateUser(loginDto.UserId, loginDto.Password);

                if (epicorResponse != null && epicorResponse.isAuthenticated)
                {
                    // Success with Epicor method
                    var token = await _tokenService.GenerateToken(new AppUser()
                    {
                        UserId = loginDto.UserId,
                        Password = loginDto.Password
                    });
                    return Ok(ServiceResponse<string>.ReturnResultWith200(token));
                }

                // Both methods failed
                return Unauthorized(new { message = "Invalid credentials" });
            }
            catch (Exception ex)
            {
                return BadRequest($"An error occurred: {ex.Message}");
            }
        }
    }
}