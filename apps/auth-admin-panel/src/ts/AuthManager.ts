export default class AuthManager {
    apiEndpoint : string;
    info : AuthServerInformation | null;
    account : Account | null;
    constructor(apiEndpoint : string) {
        this.apiEndpoint = apiEndpoint;
        this.info = null;
        this.account = null;
    }

    getAPIInformation() : Promise<AuthServerInformation> {
        return new Promise(async res => {
            var data = await fetch(this.apiEndpoint + "/api/v1/info");
            this.info = await data.json();
            res(this.info!);
        })
    }

    login(username : string, password : string, captchaToken : string | undefined) : Promise<AccountLoginResult> {
        return new Promise(async (res,rej) => {
            if (!this.info) throw new Error("Cannot login before fetching API information.");
            if (!captchaToken && this.info.hcaptcha.required) throw new Error("This API requires a valid hCaptcha token.");
            var data = await fetch(this.apiEndpoint + "/api/v1/login", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    username: username,
                    password: password,
                    captchaToken: captchaToken
                })
            });
            var json = await data.json() as AccountLoginResult;
            if (!json) throw new Error("data.json() gave null or undefined result");
            if (json.success && !json.verificationRequired) {
                this.account = {
                    username: json.username!,
                    email: json.email!,
                    sessionToken: json.token!,
                    rank: json.rank!
                }
            }
            res(json);
        })
    }

    loadSession(token : string) {
        return new Promise<SessionResult>(async (res, rej) => {
            var data = await fetch(this.apiEndpoint + "/api/v1/session", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: token,
                })
            });
            var json = await data.json() as SessionResult;
            if (json.success) {
                this.account = {
                    sessionToken: token,
                    username: json.username!,
                    email: json.email!,
                    rank: json.rank!
                };
            }
            res(json);
        })
    }

    logout() {
        return new Promise<LogoutResult>(async res => {
            if (!this.account) throw new Error("Cannot log out without logging in first");
            var data = await fetch(this.apiEndpoint + "/api/v1/logout", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account.sessionToken
                })
            });
            var json = await data.json() as LogoutResult;
            this.account = null;
            res(json);
        })
    }

    listUsers(resultsPerPage : number, page : number, filterUsername : string | undefined, orderBy : string | undefined, orderByDescending : boolean) {
        return new Promise<ListUsersResult>(async res => {
            if (!this.account) throw new Error("Cannot list users without logging in first");
            var data = await fetch(this.apiEndpoint + "/api/v1/admin/users", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account.sessionToken,
                    resultsPerPage: resultsPerPage,
                    page: page,
                    filterUsername: filterUsername,
                    orderBy: orderBy,
                    orderByDescending: orderByDescending
                })
            });
            var json = await data.json() as ListUsersResult;
            res(json);
        });
    }

    updateUser(username : string, newRank : number | undefined = undefined, developer : boolean | undefined = undefined) {
        return new Promise<UpdateUserResult>(async res => {
            if (!this.account) throw new Error("Cannot update rank without logging in first");
            var data = await fetch(this.apiEndpoint + "/api/v1/admin/updateuser", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account.sessionToken,
                    username: username,
                    rank: newRank,
                    developer: developer,
                })
            });
            var json = await data.json() as UpdateUserResult;
            res(json);
        });
    }

    setUserBan(username : string, banned : boolean, reason : string | undefined = undefined) {
        return new Promise<BanResult>(async res => {
            if (!this.account) throw new Error("Cannot ban/unban without logging in first");
            var data = await fetch(this.apiEndpoint + "/api/v1/admin/ban", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account.sessionToken,
                    username: username,
                    banned: banned,
                    reason: reason
                })
            });
            var json = await data.json() as BanResult;
            res(json);
        });
    }

    listBots(resultsPerPage : number, page : number, owner : string | undefined) {
        return new Promise<ListBotsResult>(async res => {
            var data = await fetch(this.apiEndpoint + "/api/v1/bots/list", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account!.sessionToken,
                    resultsPerPage: resultsPerPage,
                    page: page,
                    owner: owner
                })
            });
            var json = await data.json() as ListBotsResult;
            res(json);
        });
    }

    createBot(username : string) {
        return new Promise<CreateBotResult>(async res => {
            if (!this.account) throw new Error("Cannot create bot without logging in first");
            var data = await fetch(this.apiEndpoint + "/api/v1/bots/create", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account.sessionToken,
                    username: username
                })
            });
            var json = await data.json() as CreateBotResult;
            res(json);
        });
    }

    adminUpdateBot(username : string, newRank : number | undefined) {
        return new Promise<AdminUpdateBotResult>(async res => {
            if (!this.account) throw new Error("Cannot update bot without logging in first");
            var data = await fetch(this.apiEndpoint + "/api/v1/admin/updatebot", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    token: this.account.sessionToken,
                    username: username,
                    rank: newRank
                })
            });
            var json = await data.json() as AdminUpdateBotResult;
            res(json);
        });
    }
}

export interface AuthServerInformation {
    registrationOpen : boolean;
    hcaptcha : {
        required : boolean;
        siteKey : string | undefined;
    };
}

export interface AccountLoginResult {
    success : boolean;
    token : string | undefined;
    error : string | undefined;
    verificationRequired : boolean | undefined;
    email : string | undefined;
    username : string | undefined;
    rank : number | undefined;
    developer : boolean | undefined;
}

export interface SessionResult {
    success : boolean;
    error : string | undefined;
    banned : boolean;
    username : string | undefined;
    email : string | undefined;
    rank : number | undefined;
    developer : boolean | undefined;
}

export interface LogoutResult {
    success : boolean;
    error : string | undefined;
}

export interface Account {
    username : string;
    email : string;
    sessionToken : string;
    rank : number;
}

export interface User {
    id : number;
    username : string;
    email : string;
    rank : number;
    banned : boolean;
    banReason : string;
    dateOfBirth : string;
    dateJoined : string;
    registrationIp : string;
    developer : boolean;
}

export interface ListUsersResult {
    success : boolean;
    error : string | undefined;
    totalPageCount : number | undefined;
    users : User[] | undefined;
}

export interface UpdateUserResult {
    success : boolean;
    error : string | undefined;
}

export interface Bot {
    id : number;
    username : string;
    rank : number;
    owner : string;
    created : string;
}

export interface ListBotsResult {
    success : boolean;
    error : string | undefined;
    totalPageCount : number | undefined;
    bots : Bot[] | undefined;
}

export interface CreateBotResult {
    success : boolean;
    error : string | undefined;
    token : string | undefined;
}

export interface AdminUpdateBotResult {
    success : boolean;
    error : string | undefined;
}

export interface BanResult {
    success : boolean;
    error : string | undefined;
}