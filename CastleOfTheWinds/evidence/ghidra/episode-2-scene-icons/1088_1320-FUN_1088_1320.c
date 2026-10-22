// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:1320; signature and types are provisional.
// Calls: [USER::LOADICON]
// Callers: [FUN_1088_12b8]

void __stdcall16far FUN_1088_1320(int param_1,int param_2)

{
  undefined1 uVar1;
  undefined2 unaff_CS;
  
  if (param_2 == 0xb) {
    uVar1 = *(undefined1 *)(param_1 + 0x516);
  }
  else {
    uVar1 = *(undefined1 *)(param_2 + 0x4da);
  }
  LOADICON(unaff_CS,uVar1,0);
  return;
}


