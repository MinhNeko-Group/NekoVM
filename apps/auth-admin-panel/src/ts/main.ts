import * as bootstrap from 'bootstrap';
// trick parcel into including bootstrap js
bootstrap;
import { Config } from '../../Config.js';
import AuthManager from './AuthManager.js';

const elements = {
    accountDropdownUsername: document.getElementById('accountDropdownUsername') as HTMLSpanElement,
    navbarNav: document.getElementById('navbarNav') as HTMLDivElement,
    loginView: document.getElementById('loginView') as HTMLDivElement,
    adminView: document.getElementById('adminView') as HTMLDivElement,

    loadingText: document.getElementById('loadingText') as HTMLParagraphElement,
    adminLoginForm: document.getElementById('adminLoginForm') as HTMLFormElement,
    loginUsername: document.getElementById('loginUsername') as HTMLInputElement,
    loginPassword: document.getElementById('loginPassword') as HTMLInputElement,
    loginCaptcha: document.getElementById('loginCaptcha') as HTMLDivElement,

    accountLogoutButton: document.getElementById('accountLogoutButton') as HTMLAnchorElement,

    searchUsersForm: document.getElementById('searchUsersForm') as HTMLFormElement,
    usernameFilter: document.getElementById('usernameFilter') as HTMLInputElement,
    userSortBy: document.getElementById('userSortBy') as HTMLSelectElement,
    userSortDescending: document.getElementById('userSortDescending') as HTMLInputElement,

    usersPage: document.getElementById('usersPage') as HTMLInputElement,
    usersPerPage: document.getElementById('usersPerPage') as HTMLInputElement,
    usersPageCount: document.getElementById('usersPageCount') as HTMLSpanElement,
    usersPrevPage: document.getElementById('usersPrevPage') as HTMLButtonElement,
    usersNextPage: document.getElementById('usersNextPage') as HTMLButtonElement,
    usersTableBody: document.getElementById('usersTableBody') as HTMLTableSectionElement,

    botsPage: document.getElementById('botsPage') as HTMLInputElement,
    botsPerPage: document.getElementById('botsPerPage') as HTMLInputElement,
    botsPageCount: document.getElementById('botsPageCount') as HTMLSpanElement,
    botsPrevPage: document.getElementById('botsPrevPage') as HTMLButtonElement,
    botsNextPage: document.getElementById('botsNextPage') as HTMLButtonElement,

    usersNavLink: document.getElementById('usersNavLink') as HTMLAnchorElement,
    botsNavLink: document.getElementById('botsNavLink') as HTMLAnchorElement,
    
    usersView: document.getElementById('usersView') as HTMLDivElement,
    botsView: document.getElementById('botsView') as HTMLDivElement,

    searchBotsForm: document.getElementById('searchBotsForm') as HTMLFormElement,
    searchBotsOwner: document.getElementById('searchBotsOwner') as HTMLInputElement,
    botsTableBody: document.getElementById('botsTableBody') as HTMLTableSectionElement,

    createBotForm: document.getElementById('createBotForm') as HTMLFormElement,
    createBotUsername: document.getElementById('createBotUsername') as HTMLInputElement,
};

const RankString = {
    1: "User",
    2: "Administrator",
    3: "Moderator",
};

var auth : AuthManager = new AuthManager(Config.APIEndpoint);
var hcaptchaid : string;

elements.adminLoginForm.addEventListener('submit', async e => {
    e.preventDefault();
    var hcaptchaToken = undefined;
    if (auth!.info!.hcaptcha.required) {
        var response = hcaptcha.getResponse(hcaptchaid);
        if (response === "") {
            alert("Missing captcha!");
            return false;
        }
        hcaptchaToken = response;
    }
    var result = await auth.login(elements.loginUsername.value, elements.loginPassword.value, hcaptchaToken);
    elements.loginUsername.value = "";
    elements.loginPassword.value = "";
    if (auth!.info!.hcaptcha.required) hcaptcha.reset(hcaptchaid);
    if (result.success) {
        if (result.rank !== 2 && result.rank !== 3) {
            if (!result.developer) {
                alert("You have no power here!");
                await auth.logout();
                return false;
            }
            elements.usersNavLink.style.display = "none";
            loadBotsView();
        } else loadUsersView();
        localStorage.setItem(`collabvm_session_${new URL(Config.APIEndpoint).host}`, result.token!);
        loadAdminView();
    } else {
        alert("Login failed: " + result.error);
    }
    return false;
});
elements.accountLogoutButton.addEventListener('click', async () => {
    await auth.logout();
    localStorage.removeItem(`collabvm_session_${new URL(Config.APIEndpoint).host}`);
    loadLoginForm();
});

elements.searchUsersForm.addEventListener('submit', async e => {
    e.preventDefault();
    var usernameFilter = elements.usernameFilter.value;
    var sortBy = elements.userSortBy.value;
    var sortDescending = elements.userSortDescending.checked;
    var page = parseInt(elements.usersPage.value);
    var perPage = parseInt(elements.usersPerPage.value);
    var data = await auth.listUsers(perPage, page, usernameFilter, sortBy, sortDescending);
    if (!data.success) {
        alert("Failed to list users: " + data.error);
        return false;
    }
    if (page > data.totalPageCount!) {
        elements.usersPage.value = data.totalPageCount!.toString(10);
        elements.searchUsersForm.requestSubmit();
        return false;
    }
    elements.usersTableBody.innerHTML = "";
    elements.usersPageCount.innerText = data.totalPageCount!.toString(10);
    elements.usersPage.max = data.totalPageCount!.toString(10);
    if (page == data.totalPageCount) elements.usersNextPage.disabled = true;
    else elements.usersNextPage.disabled = false;
    if (page == 1) elements.usersPrevPage.disabled = true;
    else elements.usersPrevPage.disabled = false;
    data.users?.forEach(user => {
        var row = elements.usersTableBody.insertRow();
        var cell = row.insertCell();
        cell.innerText = user.id.toString(10);
        cell = row.insertCell();
        cell.innerText = user.username;
        cell = row.insertCell();
        cell.innerText = user.email;
        cell = row.insertCell();
        // Rank dropdown
        if (auth.account!.rank === 2) {
            var rankSelect = document.createElement('select');
            rankSelect.classList.add('form-select');
            rankSelect.innerHTML = `<option value="1">User</option><option value="2">Administrator</option><option value="3">Moderator</option>`;
            rankSelect.value = user.rank.toString(10);
            rankSelect.addEventListener('change', async e => {
                var newRank = parseInt(rankSelect.value);
                // @ts-ignore
                if (!window.confirm(`Are you sure you want to set ${user.username}'s rank to ${RankString[newRank]}?`)) {
                    e.preventDefault();
                    rankSelect.value = user.rank.toString(10);
                    return false;
                }
                var result = await auth.updateUser(user.username, newRank);
                if (!result.success) {
                    alert("Failed to set rank: " + result.error);
                }
            });
            cell.appendChild(rankSelect);
        } else {
            // @ts-ignore
            cell.innerText = RankString[user.rank];
        }
        cell = row.insertCell();
        var bannedCheckbox = document.createElement('input');
        bannedCheckbox.type = 'checkbox';
        bannedCheckbox.checked = user.banned;
        bannedCheckbox.addEventListener('change', async e => {
            var banned = bannedCheckbox.checked;
            if (banned) {
                var reason = window.prompt(`Enter a reason for banning ${user.username}:`);
                if (reason === null || reason === "") {
                    e.preventDefault();
                    bannedCheckbox.checked = false;
                    return false;
                }
                await auth.setUserBan(user.username, true, reason);
                banReasonCell.innerText = reason;
            } else {
                if (!window.confirm(`Are you sure you want to unban ${user.username}?`)) {
                    e.preventDefault();
                    bannedCheckbox.checked = true;
                    return false;
                }
                await auth.setUserBan(user.username, false);
                banReasonCell.innerText = "";
            }
        });
        cell.appendChild(bannedCheckbox);
        var banReasonCell = row.insertCell();
        banReasonCell.innerText = user.banReason;
        cell = row.insertCell();
        cell.innerText = user.dateOfBirth;
        cell = row.insertCell();
        cell.innerText = user.dateJoined;
        cell = row.insertCell();
        cell.innerText = user.registrationIp;
        cell = row.insertCell();
        var developerCheckbox = document.createElement('input');
        developerCheckbox.type = 'checkbox';
        developerCheckbox.checked = user.developer;
        developerCheckbox.addEventListener('change', async e => {
            var developer = developerCheckbox.checked;
            // @ts-ignore
            if (!window.confirm(`Are you sure you want to ${developer ? "grant" : "revoke"} developer status ${developer ? "to" : "from"} ${user.username}?`)) {
                e.preventDefault();
                developerCheckbox.checked = !developer;
                return false;
            }
            var result = await auth.updateUser(user.username, undefined, developer);
            if (!result.success) {
                alert("Failed to update developer status: " + result.error);
            }
        });
        cell.appendChild(developerCheckbox);
    });
    return false;
});
elements.usersNextPage.addEventListener('click', async e => {
    if (parseInt(elements.usersPage.value) >= parseInt(elements.usersPage.max)) return false;
    elements.usersPage.value = (parseInt(elements.usersPage.value) + 1).toString(10);
    elements.searchUsersForm.requestSubmit();
});
elements.usersPrevPage.addEventListener('click', async e => {
    if (parseInt(elements.usersPage.value) <= 1) return false;
    elements.usersPage.value = (parseInt(elements.usersPage.value) - 1).toString(10);
    elements.searchUsersForm.requestSubmit();
});

elements.searchBotsForm.addEventListener('submit', async e => {
    e.preventDefault();
    var owner = elements.searchBotsOwner.value;
    var page = parseInt(elements.botsPage.value);
    var perPage = parseInt(elements.botsPerPage.value);
    var data = await auth.listBots(perPage, page, owner === "" ? undefined : owner);
    if (!data.success) {
        alert("Failed to list bots: " + data.error);
        return false;
    }
    if (page > data.totalPageCount!) {
        elements.botsPage.value = data.totalPageCount!.toString(10);
        elements.searchBotsForm.requestSubmit();
        return false;
    }
    elements.botsTableBody.innerHTML = "";
    elements.botsPageCount.innerText = data.totalPageCount!.toString(10);
    elements.botsPage.max = data.totalPageCount!.toString(10);
    if (page == data.totalPageCount) elements.botsNextPage.disabled = true;
    else elements.botsNextPage.disabled = false;
    if (page == 1) elements.botsPrevPage.disabled = true;
    else elements.botsPrevPage.disabled = false;
    data.bots?.forEach(bot => {
        var row = elements.botsTableBody.insertRow();
        var cell = row.insertCell();
        cell.innerText = bot.id.toString(10);
        cell = row.insertCell();
        cell.innerText = bot.username;
        cell = row.insertCell();
        if (auth!.account!.rank === 2 || auth!.account!.username === bot.owner) {
            var rankSelect = document.createElement('select');
            rankSelect.classList.add('form-select');
            rankSelect.innerHTML = `<option value="1">User</option>${auth!.account!.rank === 2 && `<option value="2">Administrator</option>`}<option value="3">Moderator</option>`;
            rankSelect.value = bot.rank.toString(10);
            rankSelect.addEventListener('change', async e => {
                var newRank = parseInt(rankSelect.value);
                // @ts-ignore
                if (!window.confirm(`Are you sure you want to set ${bot.username}'s rank to ${RankString[newRank]}?`)) {
                    e.preventDefault();
                    rankSelect.value = bot.rank.toString(10);
                    return false;
                }
                var result = await auth.adminUpdateBot(bot.username, newRank);
                if (!result.success) {
                    alert("Failed to set rank: " + result.error);
                }
            });
            cell.appendChild(rankSelect);
        } else {
            // @ts-ignore
            cell.innerText = RankString[bot.rank];
        }
        cell = row.insertCell();
        cell.innerText = bot.owner;
        cell = row.insertCell();
        cell.innerText = bot.created;
    });
    return false;
});
elements.botsNextPage.addEventListener('click', async e => {
    if (parseInt(elements.botsPage.value) >= parseInt(elements.botsPage.max)) return false;
    elements.botsPage.value = (parseInt(elements.botsPage.value) + 1).toString(10);
    elements.searchBotsForm.requestSubmit();
});
elements.botsPrevPage.addEventListener('click', async e => {
    if (parseInt(elements.botsPage.value) <= 1) return false;
    elements.botsPage.value = (parseInt(elements.botsPage.value) - 1).toString(10);
    elements.searchBotsForm.requestSubmit();
});

elements.createBotForm.addEventListener('submit', async e => {
    e.preventDefault();
    var username = elements.createBotUsername.value;
    var result = await auth.createBot(username);
    if (!result.success) {
        alert("Failed to create bot: " + result.error);
    } else {
        alert(`Bot created successfully! Your bot's token is:\n\n${result.token}\n\nPlease save this token as it will not be shown again.`);
    }
    elements.createBotUsername.value = "";
    elements.searchBotsForm.requestSubmit();
    return false;
});

(async () => {
    await auth.getAPIInformation();
    if (auth!.info!.hcaptcha.required) {
        hcaptchaid = hcaptcha.render(elements.loginCaptcha, {
            sitekey: auth!.info!.hcaptcha.siteKey!,
        });
    }
    var token = localStorage.getItem(`collabvm_session_${new URL(Config.APIEndpoint).host}`);
    if (token) {
        var session = await auth.loadSession(token);
        if (session.success) {
            if (session.rank! !== 2 && session.rank! !== 3) {
                if (!session.developer) {
                    await auth.logout();
                    localStorage.removeItem(`collabvm_session_${new URL(Config.APIEndpoint).host}`);
                    loadLoginForm();
                }
                elements.usersNavLink.style.display = "none";
                loadBotsView();
            } else loadUsersView();
            loadAdminView();
        } else {
            localStorage.removeItem(`collabvm_session_${new URL(Config.APIEndpoint).host}`);
            loadLoginForm();
        }
    } else loadLoginForm();
})();

// nav link event listeners
elements.usersNavLink.addEventListener('click', e => {
    e.preventDefault();
    loadUsersView();
    return false;
});
elements.botsNavLink.addEventListener('click', e => {
    e.preventDefault();
    loadBotsView();
    return false;
});

function loadBotsView() {
    elements.botsPage.value = "1";
    elements.searchBotsForm.requestSubmit();
    elements.botsNavLink.classList.add('active');
    elements.usersNavLink.classList.remove('active');
    elements.usersView.style.display = "none";
    elements.botsView.style.display = "block";
}

function loadAdminView() {
    elements.loginView.style.display = "none";
    elements.adminView.style.display = "block";
    elements.navbarNav.style.display = "";
    elements.accountDropdownUsername.innerText = auth!.account!.username;
}

function loadLoginForm() {
    elements.loginView.style.display = "block";
    elements.adminView.style.display = "none";
    elements.navbarNav.setAttribute("style", "display:none!important");
    elements.loadingText.style.display = "none";
    elements.adminLoginForm.style.display = "block";
}

function loadUsersView() {
    elements.usersPage.value = "1";
    elements.searchUsersForm.requestSubmit();
    elements.usersNavLink.classList.add('active');
    elements.botsNavLink.classList.remove('active');
    elements.usersView.style.display = "block";
    elements.botsView.style.display = "none";
}