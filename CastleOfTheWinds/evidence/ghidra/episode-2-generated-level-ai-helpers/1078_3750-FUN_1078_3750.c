// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3750; signature and types are provisional.
// Calls: [FUN_1078_3794]
// Callers: [FUN_1078_1142]

void __stdcall16far FUN_1078_3750(int param_1)

{
  FUN_1078_3794(1,*(undefined1 *)(param_1 + 0x19),*(undefined1 *)(param_1 + 0x18),param_1);
  if ((*(char *)(param_1 + 0x16) == *(char *)(param_1 + 0x18)) &&
     (*(char *)(param_1 + 0x17) == *(char *)(param_1 + 0x19))) {
    *(undefined1 *)(param_1 + 0x18) = 0xff;
  }
  return;
}


