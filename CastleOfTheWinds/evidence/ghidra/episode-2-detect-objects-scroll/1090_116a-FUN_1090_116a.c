// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:116a; signature and types are provisional.
// Calls: [FUN_1068_0000, FUN_1068_1372]
// Callers: [FUN_1090_01e0]

void __stdcall16far FUN_1090_116a(int param_1)

{
  int iVar1;
  
  FUN_1068_1372(0,1,0xb);
  iVar1 = DAT_10d8_4e0a;
  if (param_1 == 0) {
    iVar1 = 0;
  }
  FUN_1068_0000(0,0,0xffff,0x3e,iVar1 + 0xf,(undefined2 *)&DAT_10d8_4dec,
                (undefined2 *)&DAT_10d8_4f1e);
  return;
}


