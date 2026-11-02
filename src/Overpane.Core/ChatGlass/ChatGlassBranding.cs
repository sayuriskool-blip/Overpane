using System.Text.Json;

namespace Overpane.Core.ChatGlass;

/// <summary>
/// The names this build shows (CGG-018, CGG-017). Hard-coded by the user's choice; internal code names, data folders,
/// settings keys and chatgpt.com addresses keep their original names.
/// </summary>
public static class ChatGlassBranding
{
    /// <summary>Program name in the window title, taskbar, tray, notifications and Settings.</summary>
    public const string ProductName = "RRStudio";

    /// <summary>The word in the website's interface that <see cref="InterfaceReplacement"/> replaces.</summary>
    public const string InterfaceWord = "ChatGPT";

    /// <summary>What <see cref="InterfaceWord"/> becomes in the website's interface text.</summary>
    public const string InterfaceReplacement = "----";

    /// <summary>
    /// CGG-017: page script, registered to run in every new document, that replaces <paramref name="word"/> with
    /// <paramref name="replacement"/> in the website's own interface: text and the placeholder, aria-label and title
    /// attributes, the composer's CSS-drawn placeholder (by a stylesheet rule), and SVG wordmarks that sit next to a
    /// visually hidden text copy of the name (the text is shown instead). It leaves conversation turns (the AI's answers and the user's messages), the composer, conversation
    /// titles, code, and anything outside chatgpt.com and openai.com untouched, and does nothing in frames.
    /// </summary>
    public static string InterfaceRenameScript(string word = InterfaceWord, string replacement = InterfaceReplacement)
    {
        ArgumentException.ThrowIfNullOrEmpty(word);
        ArgumentNullException.ThrowIfNull(replacement);

        return """
            (() => {
              'use strict';
              if (window !== window.top || globalThis.__overpaneRename) return;
              const host = location.hostname;
              const isSite = d => host === d || host.endsWith('.' + d);
              if (!isSite('chatgpt.com') && !isSite('openai.com')) return;
              Object.defineProperty(globalThis, '__overpaneRename', { value: true });

              const word = __WORD__;
              const replacement = __REPLACEMENT__;
              // Content written by the user or the AI, and anything the user edits, is never changed. Conversation
              // turns are marked data-turn-key / data-*-search-unit-key on the current site (data-message-author-role
              // and article on older versions).
              const turns = '[data-message-author-role], article, [data-turn-key], [data-chatgpt-search-unit-key], [data-content-search-unit-key], [data-code-block]';
              const content = turns + ', [contenteditable], textarea, input, a[href*="/c/"], pre, code, script, style, noscript';
              const contentForAttributes = turns + ', [contenteditable]';
              const attributes = ['placeholder', 'aria-label', 'title'];
              const observed = [...attributes, 'data-placeholder'];

              // A logo is often an SVG wordmark (role="img") next to a visually hidden text copy of the name. Once that
              // text says the replacement, show it and hide the wordmark (rules in the sheet below, keyed by a marker).
              const wordmarkMarker = 'data-overpane-wordmark';
              const revealWordmarkText = span => {
                const logo = span.nextElementSibling;
                if (logo?.tagName.toLowerCase() === 'svg' && logo.getAttribute('role') === 'img' &&
                    getComputedStyle(span).position === 'absolute' && span.offsetWidth <= 1) {
                  span.setAttribute(wordmarkMarker, '');
                }
              };
              const fixText = node => {
                const value = node.nodeValue;
                if (value && value.includes(word) && !node.parentElement?.closest(content)) {
                  node.nodeValue = value.split(word).join(replacement);
                  revealWordmarkText(node.parentElement);
                  // CGG-020: the "… can make mistakes" disclaimer under the composer gets a marker the glass style hides.
                  if (/can make mistakes/i.test(value)) {
                    (node.parentElement.closest('[data-markdown-copy=exclude]') ?? node.parentElement).setAttribute('data-overpane-disclaimer', '');
                  }
                }
              };
              const fixAttributes = element => {
                for (const name of attributes) {
                  const value = element.getAttribute(name);
                  if (value && value.includes(word) && !element.closest(contentForAttributes)) {
                    element.setAttribute(name, value.split(word).join(replacement));
                  }
                }
              };
              // The composer is an editor whose placeholder is CSS content from a data-placeholder attribute. Changing
              // the editor's DOM could upset it, so a stylesheet rule redraws that placeholder instead.
              const placeholderSheet = new CSSStyleSheet();
              const placeholders = new Set();
              placeholderSheet.replaceSync(
                `[${wordmarkMarker}] { position: static !important; width: auto !important; height: auto !important; ` +
                `clip: auto !important; clip-path: none !important; overflow: visible !important; white-space: nowrap !important; margin: 0 !important; }\n` +
                `[${wordmarkMarker}] + svg[role="img"] { display: none !important; }`);
              document.adoptedStyleSheets = [...document.adoptedStyleSheets, placeholderSheet];
              const fixPlaceholder = element => {
                const value = element.getAttribute('data-placeholder');
                if (!value || !value.includes(word) || placeholders.has(value)) return;
                placeholders.add(value);
                placeholderSheet.insertRule(
                  `[data-placeholder=${JSON.stringify(value)}]::before { content: ${JSON.stringify(value.split(word).join(replacement))} !important; }`,
                  placeholderSheet.cssRules.length);
              };

              const fixTree = root => {
                if (root.nodeType === Node.TEXT_NODE) { fixText(root); return; }
                if (root.nodeType !== Node.ELEMENT_NODE) return;
                if (root.hasAttribute('data-placeholder')) fixPlaceholder(root);
                for (const element of root.querySelectorAll('[data-placeholder]')) fixPlaceholder(element);
                if (root.closest(contentForAttributes)) return;
                fixAttributes(root);
                for (const element of root.querySelectorAll('[placeholder], [aria-label], [title]')) fixAttributes(element);
                const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
                for (let node = walker.nextNode(); node; node = walker.nextNode()) fixText(node);
              };

              const start = () => {
                fixTree(document.body);
                new MutationObserver(records => {
                  for (const record of records) {
                    if (record.type === 'characterData') fixText(record.target);
                    else if (record.type === 'attributes') {
                      if (record.attributeName === 'data-placeholder') fixPlaceholder(record.target);
                      else fixAttributes(record.target);
                    }
                    else for (const node of record.addedNodes) fixTree(node);
                  }
                }).observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: observed });
              };
              if (document.body) start(); else document.addEventListener('DOMContentLoaded', start, { once: true });
            })();
            """
            .Replace("__WORD__", JsonSerializer.Serialize(word), StringComparison.Ordinal)
            .Replace("__REPLACEMENT__", JsonSerializer.Serialize(replacement), StringComparison.Ordinal);
    }
}
