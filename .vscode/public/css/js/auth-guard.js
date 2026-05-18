function getCurrentUser() {
  const savedUser = localStorage.getItem("currentUser");

  if (!savedUser) {
    return null;
  }

  try {
    return JSON.parse(savedUser);
  } catch (error) {
    localStorage.removeItem("currentUser");
    return null;
  }
}

function requireLogin() {
  const currentUser = getCurrentUser();

  if (!currentUser) {
    alert("Please login first.");
    window.location.href = getLoginPath();
    return null;
  }

  return currentUser;
}

function requireRole(requiredRole) {
  const currentUser = requireLogin();

  if (!currentUser) {
    return null;
  }

  if (currentUser.roleName !== requiredRole) {
    alert("You are not authorized to view this page.");

    if (currentUser.roleName === "User") {
      window.location.href = getDashboardPath("User");
    } else if (currentUser.roleName === "Caterer") {
      window.location.href = getDashboardPath("Caterer");
    } else if (currentUser.roleName === "Admin") {
      window.location.href = getDashboardPath("Admin");
    } else {
      window.location.href = getLoginPath();
    }

    return null;
  }

  return currentUser;
}

function getLoginPath() {
  const path = window.location.pathname;

  if (path.includes("/dashboard/") || path.includes("/caterer/") || path.includes("/admin/")) {
    return "../login.html";
  }

  return "login.html";
}

function getDashboardPath(roleName) {
  const path = window.location.pathname;
  const isInsideFolder =
    path.includes("/dashboard/") ||
    path.includes("/caterer/") ||
    path.includes("/admin/");

  const prefix = isInsideFolder ? "../" : "";

  if (roleName === "User") {
    return prefix + "dashboard/user.html";
  }

  if (roleName === "Caterer") {
    return prefix + "dashboard/caterer.html";
  }

  if (roleName === "Admin") {
    return prefix + "dashboard/admin.html";
  }

  return prefix + "login.html";
}

function logout() {
  localStorage.removeItem("currentUser");
  localStorage.removeItem("cart");
  window.location.href = getLoginPath();
}