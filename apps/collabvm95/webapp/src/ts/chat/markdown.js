const PLACEHOLDER_PREFIX = "%%CHAT_CODE_";
const PLACEHOLDER_SUFFIX = "%%";

function escapeHtml(value) {
	return String(value)
		.replace(/&/g, "&amp;")
		.replace(/</g, "&lt;")
		.replace(/>/g, "&gt;")
		.replace(/"/g, "&quot;")
		.replace(/'/g, "&#39;");
}

function renderInlineMarkdown(value) {
	const codeSpans = [];
	const withCodePlaceholders = value.replace(/`([^`\n]+)`/g, (_, code) => {
		const index = codeSpans.length;
		codeSpans.push(`<code>${escapeHtml(code)}</code>`);
		return `${PLACEHOLDER_PREFIX}${index}${PLACEHOLDER_SUFFIX}`;
	});

	let html = escapeHtml(withCodePlaceholders);
	html = html.replace(/\*\*([^*\n]+)\*\*/g, "<strong>$1</strong>");
	html = html.replace(/(^|[^*])\*([^*\n]+)\*/g, "$1<em>$2</em>");

	for (let i = 0; i < codeSpans.length; i++) {
		html = html.replace(`${PLACEHOLDER_PREFIX}${i}${PLACEHOLDER_SUFFIX}`, codeSpans[i]);
	}

	return html;
}

export function renderChatMarkdown(value) {
	const lines = String(value ?? "")
		.replace(/\r\n?/g, "\n")
		.split("\n");

	return lines
		.map((line) => {
			if (line.trim() === "") {
				return "";
			}

			const heading = /^(#{1,6})\s+(.+)$/.exec(line);
			if (heading) {
				const level = heading[1].length;
				return `<h${level}>${renderInlineMarkdown(heading[2].trim())}</h${level}>`;
			}

			const quote = /^>\s?(.*)$/.exec(line);
			if (quote) {
				return `<blockquote>${renderInlineMarkdown(quote[1])}</blockquote>`;
			}

			return renderInlineMarkdown(line);
		})
		.join("<br>");
}
