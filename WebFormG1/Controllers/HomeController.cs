using System.Web.Mvc;
using WebFormG1.Models;

namespace WebFormG1.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        public ActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SignUp(SignUpModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var repository = new AccountRepository();
                if (repository.UsernameExists(model.Username))
                {
                    ModelState.AddModelError("Username", "That username already exists.");
                    return View(model);
                }

                var loginId = repository.CreateLogin(model);
                Session["LoginId"] = loginId;
                Session["Username"] = model.Username;
                return RedirectToAction("Register");
            }
            catch
            {
                ModelState.AddModelError("", "The database is not ready. Check the AccountDemo database.");
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var loginId = new AccountRepository().FindLoginId(model.Username, model.Password);
                if (!loginId.HasValue)
                {
                    ModelState.AddModelError("", "Username or password is incorrect.");
                    return View(model);
                }

                Session["LoginId"] = loginId.Value;
                Session["Username"] = model.Username;
                return RedirectToAction("Dashboard");
            }

            catch
            {
                ModelState.AddModelError("", "The database is not ready. Run App_Data/AccountDatabase.sql first.");
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult Register()
        {
            if (Session["LoginId"] == null)
            {
                return RedirectToAction("SignUp");
            }

            if (Session["LoginId"] != null)
            {
                var loginId = (int)Session["LoginId"];
                var username = Session["Username"].ToString();
                var model = new AccountRepository().GetRegistration(loginId, username);
                model.IsEditing = !string.IsNullOrWhiteSpace(model.FirstName);
                return View(model);
            }

            return RedirectToAction("SignUp");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterModel model)
        {
            var loggedInId = Session["LoginId"] as int?;

            if (!loggedInId.HasValue)
            {
                return RedirectToAction("SignUp");
            }

            var repository = new AccountRepository();

            if (loggedInId.HasValue)
            {
                model.Username = Session["Username"] as string;
                ModelState.Remove("Username");
                ModelState.Remove("Password");
                ModelState.Remove("ConfirmPassword");
                model.IsEditing = true;
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                if (loggedInId.HasValue)
                {
                    repository.UpdateAccount(model, loggedInId.Value);
                    TempData["Message"] = "Your registration details were saved.";
                    return RedirectToAction("Dashboard");
                }
            }
            catch
            {
                ModelState.AddModelError("", "The database is not ready. Run App_Data/AccountDatabase.sql first.");
                return View(model);
            }

            return RedirectToAction("Dashboard");
        }

        [HttpGet]
        public ActionResult Dashboard()
        {
            if (Session["LoginId"] == null)
            {
                return RedirectToAction("Login");
            }

            var username = Session["Username"] as string;
            var model = new DashboardModel
            {
                Username = username
            };

            return View(model);
        }

        [HttpGet]
        public ActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(ForgotPasswordModel model)
        {
            if (model.RecoveryMethod == "Email")
            {
                ModelState.Remove("PhoneNumber");
                if (string.IsNullOrWhiteSpace(model.Email))
                {
                    ModelState.AddModelError("Email", "Please enter your email address.");
                }
            }
            else if (model.RecoveryMethod == "Phone")
            {
                ModelState.Remove("Email");
                if (string.IsNullOrWhiteSpace(model.PhoneNumber))
                {
                    ModelState.AddModelError("PhoneNumber", "Please enter your phone number.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ViewBag.Message = model.RecoveryMethod == "Email"
                ? "Password recovery instructions would be sent to your email."
                : "Password recovery instructions would be sent to your phone number.";
            return View(model);
        }

        [HttpGet]
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public ActionResult CancelRegistration()
        {
            var loginId = Session["LoginId"] as int?;
            if (!loginId.HasValue)
            {
                return RedirectToAction("SignUp");
            }

            var username = Session["Username"] as string;
            var registration = new AccountRepository().GetRegistration(loginId.Value, username);

            if (string.IsNullOrWhiteSpace(registration.FirstName))
            {
                new AccountRepository().DeleteIncompleteAccount(loginId.Value);
                Session.Clear();
                return RedirectToAction("SignUp");
            }

            return RedirectToAction("Dashboard");
        }

        [HttpGet]
        public ActionResult Profile()
        {
            if (Session["LoginId"] == null)
            {
                return RedirectToAction("Login");
            }

            return RedirectToAction("Register");
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }
    }
}