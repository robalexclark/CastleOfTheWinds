// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:0bf6; signature and types are provisional.
// Calls: [FUN_1078_0000, FUN_1040_1db8, FUN_1038_07d4]
// Callers: [FUN_1028_0000]

void __stdcall16far FUN_1038_0bf6(undefined2 param_1,undefined2 param_2)

{
  undefined2 uVar1;
  char *pcVar2;
  undefined2 local_6;
  
  pcVar2 = (char *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf2);
  if ((*pcVar2 == '\x12') || (*pcVar2 == '\x13')) {
    if (*pcVar2 == '\x12') {
      uVar1 = 8;
    }
    else {
      uVar1 = 0x10;
    }
    local_6 = FUN_1040_1db8(1,0,uVar1);
    if (local_6 != 0) {
      FUN_1078_0000(local_6);
    }
  }
  FUN_1038_07d4(local_6,param_1,param_2);
  return;
}


