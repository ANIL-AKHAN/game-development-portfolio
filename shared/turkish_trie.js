/**
 * TURKISH TRIE (PREFIX TREE)
 * Fast O(L) validation for Turkish words and prefixes.
 */

class TrieNode {
  constructor() {
    this.children = {};
    this.isEndOfWord = false;
  }
}

class TurkishTrie {
  constructor() {
    this.root = new TrieNode();
  }

  // Normalize Turkish characters to lowercase
  normalize(str) {
    if (!str) return '';
    return str.toLocaleLowerCase('tr-TR').trim();
  }

  insert(word) {
    const w = this.normalize(word);
    let curr = this.root;
    for (let char of w) {
      if (!curr.children[char]) {
        curr.children[char] = new TrieNode();
      }
      curr = curr.children[char];
    }
    curr.isEndOfWord = true;
  }

  insertBatch(wordList) {
    for (let w of wordList) {
      this.insert(w);
    }
  }

  isValidWord(word) {
    const w = this.normalize(word);
    let curr = this.root;
    for (let char of w) {
      if (!curr.children[char]) return false;
      curr = curr.children[char];
    }
    return curr.isEndOfWord;
  }

  isValidPrefix(prefix) {
    const p = this.normalize(prefix);
    let curr = this.root;
    for (let char of p) {
      if (!curr.children[char]) return false;
      curr = curr.children[char];
    }
    return true;
  }
}

window.TurkishTrie = TurkishTrie;
