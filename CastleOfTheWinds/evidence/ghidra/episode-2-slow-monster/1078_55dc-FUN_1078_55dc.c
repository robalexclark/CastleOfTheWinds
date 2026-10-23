// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:55dc; signature and types are provisional.
// Calls: []
// Callers: [FUN_1090_3242, FUN_1090_0808, FUN_1090_3390, FUN_1090_34b8, FUN_1090_355a, FUN_1090_311a]

void __stdcall16far FUN_1078_55dc(int param_1)

{
  *(byte *)(param_1 + 10) = *(byte *)(param_1 + 10) | 0x85;
  *(byte *)(param_1 + 10) = *(byte *)(param_1 + 10) & 0xf7;
  *(undefined2 *)(param_1 + 0x1a) =
       CONCAT11((char)((uint)*(undefined2 *)(param_1 + 0x1a) >> 8),
                (char)*(undefined2 *)(param_1 + 0x1a) + -10);
  *(undefined1 *)(param_1 + 0x18) = DAT_10d8_4e22;
  *(undefined1 *)(param_1 + 0x19) = DAT_10d8_4e23;
  return;
}


