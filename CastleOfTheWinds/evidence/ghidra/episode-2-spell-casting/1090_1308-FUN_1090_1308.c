// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:1308; signature and types are provisional.
// Calls: [FUN_10d0_049e, FUN_10d0_08d4, FUN_1030_00ca, FUN_1050_196c, FUN_1018_01b2, FUN_1060_0808]
// Callers: [FUN_1090_01e0]

void __cdecl16far FUN_1090_1308(void)

{
  undefined2 *puVar1;
  int unaff_BP;
  undefined1 local_84 [128];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  puVar1 = (undefined2 *)FUN_1018_01b2(0xf);
  if (puVar1 != (undefined2 *)0x0) {
    FUN_1050_196c(3,*puVar1);
    FUN_1060_0808(0,1,local_84,puVar1);
    FUN_1030_00ca(1,local_84);
    FUN_10d0_049e();
    if (DAT_10d8_4fce == '\x02') {
      FUN_10d0_08d4();
    }
  }
  return;
}


