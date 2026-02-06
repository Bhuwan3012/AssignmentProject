var app = angular.module("taskApp", []);

app.controller("taskController", function ($scope, $http) {



    $scope.isSignup = false;

    var loginApiUrl = "https://localhost:7246/api/Auth/Login";
    var signupApiUrl = "https://localhost:7246/api/Auth/Signup";

    $scope.login = {};
    $scope.signup = {};

    // Show Signup Form
    $scope.showSignup = function () {
        $scope.isSignup = true;
        $scope.login = {};
    };

    // Show Login Form
    $scope.showLogin = function () {
        $scope.isSignup = false;
        $scope.signup = {};
    };

    // SIGNUP
    $scope.doSignup = function () {

        if (!$scope.signup.fullName || !$scope.signup.username || !$scope.signup.password) {
            alert("Full Name, Username, Password required!");
            return;
        }

        $http.post(signupApiUrl, $scope.signup)
            .then(function (res) {

                alert("Signup Successfully! Your ID: " + res.data.uniqueId);
                $scope.showLogin();

            }, function (err) {
                alert(err.data.message || "Signup Failed!");
                console.log(err);
            });
    };

    // LOGIN
    $scope.doLogin = function () {

        if (!$scope.login.username || !$scope.login.password) {
            alert("Username and Password required!");
            return;
        }

        $http.post(loginApiUrl, $scope.login)
            .then(function (res) {

                localStorage.setItem("token", res.data.token);
                localStorage.setItem("username", res.data.username);
                localStorage.setItem("fullName", res.data.fullName);
                localStorage.setItem("uniqueId", res.data.uniqueId);

                localStorage.setItem("loggedUser", JSON.stringify({
                    name: res.data.fullName,
                    uniqueId: res.data.uniqueId
                }));

                alert("Login Successfully!");

                // redirect privacy page
                window.location.href = "/Home/Privacy";

            }, function (err) {
                alert(err.data.message || "Invalid Username or Password!");
                console.log(err);
            });
    };



    var apiBaseUrl = "https://localhost:7246/api/TaskApi";

    $scope.tasks = [];
    $scope.task = {};
    $scope.isEdit = false;

    // LOAD ALL TASKS
    $scope.loadTasks = function () {
        $http.get(apiBaseUrl + "/GetAll")
            .then(function (res) {
                $scope.tasks = res.data;
            }, function (err) {
                alert("Error loading tasks");
                console.log(err);
            });
    };

    // CREATE TASK
    $scope.createTask = function () {

        if (!$scope.task.taskTitle || !$scope.task.taskDescription || !$scope.task.taskDueDate || !$scope.task.taskStatus) {
            alert("Title, Description, Due Date, Status are required!");
            return;
        }

        $http.post(apiBaseUrl + "/Create", $scope.task)
            .then(function (res) {
                alert("Task Created Successfully!");
                $scope.loadTasks();
                $scope.clearForm();
            }, function (err) {
                alert("Error creating task");
                console.log(err);
            });
    };

    // EDIT TASK (Only Fill Form)
    $scope.editTask = function (t) {
        $scope.task = angular.copy(t);
        $scope.isEdit = true;
    };

    // UPDATE TASK
    $scope.updateTask = function () {

        if (!$scope.task.taskId) {
            alert("TaskId missing!");
            return;
        }

        $http.put(apiBaseUrl + "/Update/" + $scope.task.taskId, $scope.task)
            .then(function (res) {
                alert("Task Updated Successfully!");
                $scope.loadTasks();
                $scope.clearForm();
            }, function (err) {
                alert("Error updating task");
                console.log(err);
            });
    };

    // DELETE TASK
    $scope.deleteTask = function (taskId) {

        if (!confirm("Are you sure you want to delete?")) {
            return;
        }

        $http.delete(apiBaseUrl + "/Delete/" + taskId)
            .then(function (res) {
                alert("Task Deleted Successfully!");
                $scope.loadTasks();
            }, function (err) {
                alert("Error deleting task");
                console.log(err);
            });
    };

    // SEARCH TASK
    $scope.searchTask = function () {

        if (!$scope.searchText || $scope.searchText.trim() === "") {
            $scope.loadTasks();
            return;
        }

        $http.get(apiBaseUrl + "/Search/" + $scope.searchText)
            .then(function (res) {
                $scope.tasks = res.data;
            }, function (err) {
                alert("Error searching task");
                console.log(err);
            });
    };

    // CLEAR FORM
    $scope.clearForm = function () {
        $scope.task = {};
        $scope.isEdit = false;
    };

    
});