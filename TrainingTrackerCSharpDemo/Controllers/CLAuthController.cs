// Module Name: CLAuthController.cs
// Purpose: Request/Response controller for authentication and member registration.
// Description: Exposes Login and RegisterMember endpoints following CL*Controller conventions,
//              delegating business logic to BLAuth and returning Response { IsError, Message, Data }.
// Author: Milan Bhadarka

using TrainingTrackerCSharpDemo.BL;
using TrainingTrackerCSharpDemo.Models;
using TrainingTrackerCSharpDemo.Models.DTO;

namespace TrainingTrackerCSharpDemo.Controllers
{
    /// <summary>
    /// Controller handling member login and account registration requests.
    /// </summary>
    public class CLAuthController : CLBaseController
    {
        private readonly BLAuth _blAuth = new BLAuth();

        /// <summary>
        /// Authenticates a user and returns active session details.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main() authentication menu
        /// Process Logic:
        /// 1. Delegates login verification to BLAuth.Login().
        /// 2. Wraps authenticated dtoUserSession in Response.Success().
        /// </remarks>
        /// <param name="dto">Login credentials DTO.</param>
        /// <returns>Response containing dtoUserSession on success.</returns>
        public Response Login(dtoLogin dto)
        {
            return ExecuteAnonymous(() =>
            {
                var session = _blAuth.Login(dto);
                return Response.Success(session, $"Welcome back, {session.MemberName} ({session.RoleName})!");
            });
        }

        /// <summary>
        /// Registers a new Trainee or staff member and auto-seeds batch topic progress rows.
        /// </summary>
        /// <remarks>
        /// Called from: Program.Main() registration menu
        /// Process Logic:
        /// 1. Delegates transactional registration lifecycle to BLAuth.RegisterMember().
        /// 2. Returns created Member with masked password inside Response.
        /// </remarks>
        /// <param name="dto">Member registration DTO.</param>
        /// <returns>Response containing newly created Member.</returns>
        public Response RegisterMember(dtoRegisterMember dto)
        {
            return ExecuteAnonymous(() =>
            {
                var member = _blAuth.RegisterMember(dto);
                return Response.Success(member, $"Account created for '{member.MemberName}'.");
            });
        }
    }
}
